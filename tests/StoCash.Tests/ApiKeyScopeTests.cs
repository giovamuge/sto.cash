using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// What a key may reach. Scopes narrow a key to one area, to read or to
/// change; no key, however wide, can manage keys or the webhook secret.
/// </summary>
public sealed class ApiKeyScopeTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task A_key_cannot_issue_keys_or_rotate_the_webhook_secret()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var key = await CreateKeyAsync(client, session, scopes: null);

		var issue = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			key,
			new { name = "Wider", scopes = (string[]?)null }
		);
		var rotate = await SendAsync(client, HttpMethod.Post, "/webhooks/secret/rotate", key);

		Assert.Equal(HttpStatusCode.Forbidden, issue.StatusCode);
		Assert.Equal(HttpStatusCode.Forbidden, rotate.StatusCode);
	}

	[Fact]
	public async Task A_read_scope_reaches_its_area_to_read_and_nothing_else()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var key = await CreateKeyAsync(client, session, scopes: ["payments:read"]);

		var list = await SendAsync(client, HttpMethod.Get, "/payments", key);
		var create = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			key,
			new { amount = 10m, currency = "EUR" }
		);
		var accounts = await SendAsync(client, HttpMethod.Get, "/payout-accounts", key);

		Assert.Equal(HttpStatusCode.OK, list.StatusCode);
		Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
		Assert.Equal(HttpStatusCode.Forbidden, accounts.StatusCode);
	}

	[Fact]
	public async Task An_unknown_scope_is_refused_rather_than_issued()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new { name = "Typo", scopes = new[] { "payment:read" } }
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	private static async Task<string> CreateKeyAsync(
		HttpClient client,
		string session,
		string[]? scopes
	)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new { name = "Integration", scopes }
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<IssuedKeyPayload>())!.Secret;
	}

	private sealed record IssuedKeyPayload(string Secret);
}
