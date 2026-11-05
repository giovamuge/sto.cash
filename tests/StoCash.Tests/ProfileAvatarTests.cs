using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The profile picture through the real host: the owner sets and removes it,
/// a visitor sees it exactly when they could see the page, and anything that
/// is not a JPEG or PNG is refused whatever its header says.
/// </summary>
public sealed class ProfileAvatarTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private static readonly byte[] Png =
	[
		0x89,
		0x50,
		0x4E,
		0x47,
		0x0D,
		0x0A,
		0x1A,
		0x0A,
		1,
		2,
		3,
		4,
	];

	private sealed record IdPayload(Guid Id);

	private sealed record ProfilePayload(bool HasAvatar);

	private static async Task<string> PublishAsync(HttpClient client, string session)
	{
		var slug = $"a{Guid.NewGuid():N}"[..20];
		var account = await SendAsync(
			client,
			HttpMethod.Post,
			"/payout-accounts",
			session,
			new { displayName = "Conto", payPalHandle = "anna" }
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
				displayName = "Anna",
				payoutAccountIds = new[] { accountId },
			}
		);
		saved.EnsureSuccessStatusCode();
		return slug;
	}

	private static Task<HttpResponseMessage> PutAvatarAsync(
		HttpClient client,
		string session,
		byte[] bytes
	)
	{
		var request = new HttpRequestMessage(HttpMethod.Put, "/profile/avatar")
		{
			Content = new ByteArrayContent(bytes),
		};
		request.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session);
		return client.SendAsync(request);
	}

	[Fact]
	public async Task The_owner_sets_it_and_a_visitor_sees_it()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var slug = await PublishAsync(client, session);

		Assert.Equal(
			HttpStatusCode.NoContent,
			(await PutAvatarAsync(client, session, Png)).StatusCode
		);

		var own = await SendAsync(client, HttpMethod.Get, "/profile", session);
		Assert.True((await own.Content.ReadFromJsonAsync<ProfilePayload>())!.HasAvatar);

		var picture = await client.GetAsync($"/u/{slug}/avatar");
		Assert.Equal(HttpStatusCode.OK, picture.StatusCode);
		Assert.Equal("image/png", picture.Content.Headers.ContentType!.MediaType);
		Assert.Equal(Png, await picture.Content.ReadAsByteArrayAsync());
	}

	[Fact]
	public async Task A_page_behind_a_code_hides_its_picture()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var slug = await PublishAsync(client, session);
		await PutAvatarAsync(client, session, Png);

		var locked = await SendAsync(
			client,
			HttpMethod.Put,
			"/profile/passcode",
			session,
			new { passcode = "123456" }
		);
		locked.EnsureSuccessStatusCode();

		Assert.Equal(
			HttpStatusCode.NotFound,
			(await client.GetAsync($"/u/{slug}/avatar")).StatusCode
		);
	}

	[Fact]
	public async Task Something_that_is_not_an_image_is_refused()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		await PublishAsync(client, session);

		var response = await PutAvatarAsync(client, session, "<svg onload=alert(1)>"u8.ToArray());

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	[Fact]
	public async Task Removing_it_leaves_no_picture()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var slug = await PublishAsync(client, session);
		await PutAvatarAsync(client, session, Png);

		var removed = await SendAsync(client, HttpMethod.Delete, "/profile/avatar", session);

		Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
		Assert.Equal(
			HttpStatusCode.NotFound,
			(await client.GetAsync($"/u/{slug}/avatar")).StatusCode
		);
	}
}
