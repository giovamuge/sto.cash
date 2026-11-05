using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Issuing and rotating the key an account's callbacks are signed with, end to
/// end against the real host.
/// </summary>
public sealed class WebhookSecretTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private static async Task<IssuedPayload> RotateAsync(HttpClient client, string session)
	{
		var response = await SendAsync(client, HttpMethod.Post, "/webhooks/secret/rotate", session);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<IssuedPayload>())!;
	}

	[Fact]
	public async Task An_account_starts_with_no_signing_key()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(client, HttpMethod.Get, "/webhooks/secret", session);
		response.EnsureSuccessStatusCode();

		var status = await response.Content.ReadFromJsonAsync<StatusPayload>();

		Assert.False(status!.Configured);
		Assert.Null(status.SecretPreview);
	}

	[Fact]
	public async Task Rotating_issues_a_key_and_reports_only_its_preview_afterwards()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var issued = await RotateAsync(client, session);
		Assert.StartsWith("whsec_", issued.Secret, StringComparison.Ordinal);

		var response = await SendAsync(client, HttpMethod.Get, "/webhooks/secret", session);
		var status = await response.Content.ReadFromJsonAsync<StatusPayload>();

		Assert.True(status!.Configured);
		Assert.StartsWith(status.SecretPreview!, issued.Secret, StringComparison.Ordinal);

		// The key itself is returned by the rotate call and never again.
		Assert.DoesNotContain(
			issued.Secret,
			await response.Content.ReadAsStringAsync(),
			StringComparison.Ordinal
		);
	}

	[Fact]
	public async Task Rotating_again_returns_a_different_key()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var first = await RotateAsync(client, session);
		var second = await RotateAsync(client, session);

		Assert.NotEqual(first.Secret, second.Secret);
	}

	[Fact]
	public async Task The_key_is_not_readable_without_a_credential()
	{
		var client = factory.CreateClient();

		var response = await client.GetAsync("/webhooks/secret");

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	/// <summary>
	/// It is per account, so one account's key says nothing about another's.
	/// </summary>
	[Fact]
	public async Task Two_accounts_hold_different_keys()
	{
		var client = factory.CreateClient();

		var mine = await RotateAsync(client, await SignedInSessionAsync(client, factory));
		var theirs = await RotateAsync(client, await SignedInSessionAsync(client, factory));

		Assert.NotEqual(mine.Secret, theirs.Secret);
	}

	private sealed record IssuedPayload(string Secret, DateTimeOffset IssuedAt);

	private sealed record StatusPayload(
		bool Configured,
		string? SecretPreview,
		DateTimeOffset? IssuedAt
	);
}
