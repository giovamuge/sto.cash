using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// sto.cash/{slug} through the real host: open by default, closed behind a
/// code when the owner sets one, and opened again only by the token the code
/// earns — carried in a header, never in the URL.
/// </summary>
public sealed class PublicProfileTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private static string UniqueSlug() => $"p{Guid.NewGuid():N}"[..20];

	private static async Task<string> PublishAsync(HttpClient client, string session, string slug)
	{
		var account = await SendAsync(
			client,
			HttpMethod.Post,
			"/payout-accounts",
			session,
			new
			{
				displayName = "Conto",
				iban = "IT60X0542811101000000123456",
				holderName = "Anna Rossi",
			}
		);
		var accountId = (await account.Content.ReadFromJsonAsync<IdPayload>())!.Id;

		var saved = await SendAsync(
			client,
			HttpMethod.Put,
			"/profile",
			session,
			new
			{
				slug,
				displayName = "Anna Rossi",
				payoutAccountIds = new[] { accountId },
			}
		);
		saved.EnsureSuccessStatusCode();
		return slug;
	}

	[Fact]
	public async Task An_open_profile_is_readable_by_anyone()
	{
		var client = factory.CreateClient();
		var slug = await PublishAsync(
			client,
			await SignedInSessionAsync(client, factory),
			UniqueSlug()
		);

		var view = await client.GetFromJsonAsync<ProfilePayload>($"/u/{slug}");

		Assert.Equal("Anna Rossi", view!.DisplayName);
		Assert.Equal("IT60X0542811101000000123456", Assert.Single(view.Methods).Iban);
	}

	[Fact]
	public async Task A_code_closes_the_page_until_it_is_typed()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var slug = await PublishAsync(client, session, UniqueSlug());

		var set = await SendAsync(
			client,
			HttpMethod.Put,
			"/profile/passcode",
			session,
			new { passcode = "482915" }
		);
		Assert.Equal(HttpStatusCode.NoContent, set.StatusCode);

		Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/u/{slug}")).StatusCode);

		var wrong = await client.PostAsJsonAsync($"/u/{slug}/unlock", new { passcode = "000000" });
		Assert.Equal(HttpStatusCode.Forbidden, wrong.StatusCode);

		var right = await client.PostAsJsonAsync($"/u/{slug}/unlock", new { passcode = "482915" });
		var token = (await right.Content.ReadFromJsonAsync<UnlockPayload>())!.AccessToken;

		using var request = new HttpRequestMessage(HttpMethod.Get, $"/u/{slug}");
		request.Headers.Add("X-Profile-Access", token);
		Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(request)).StatusCode);
	}

	[Fact]
	public async Task A_taken_slug_is_a_conflict_not_a_takeover()
	{
		var client = factory.CreateClient();
		var slug = await PublishAsync(
			client,
			await SignedInSessionAsync(client, factory),
			UniqueSlug()
		);

		var other = await SignedInSessionAsync(client, factory);
		var availability = await SendAsync(
			client,
			HttpMethod.Get,
			$"/profile/slug-availability?slug={slug}",
			other
		);

		Assert.False(
			(await availability.Content.ReadFromJsonAsync<AvailabilityPayload>())!.Available
		);
		await Assert.ThrowsAsync<HttpRequestException>(() => PublishAsync(client, other, slug));
	}

	[Fact]
	public async Task An_unknown_slug_is_not_found()
	{
		var client = factory.CreateClient();

		Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/u/nobody-here")).StatusCode);
	}

	private sealed record IdPayload(Guid Id);

	private sealed record MethodPayload(string? Iban);

	private sealed record ProfilePayload(string DisplayName, List<MethodPayload> Methods);

	private sealed record UnlockPayload(string AccessToken);

	private sealed record AvailabilityPayload(bool Available);
}
