using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// API keys against the real host: mint one, use it as a bearer credential
/// exactly as a third-party service would, and revoke it.
/// </summary>
public sealed class ApiKeyFlowTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Create_ReturnsTheSecretOnceAndOnlyAPreviewAfterwards()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var issued = await CreateKeyAsync(client, session);

		Assert.StartsWith("sk_", issued.Secret, StringComparison.Ordinal);
		Assert.StartsWith(issued.Key.KeyPreview, issued.Secret, StringComparison.Ordinal);

		var listed = await SendAsync(client, HttpMethod.Get, "/api-keys", session);
		var keys = await listed.Content.ReadFromJsonAsync<List<KeyPayload>>();

		Assert.Equal(
			issued.Key.KeyPreview,
			keys!.Single(key => key.Id == issued.Key.Id).KeyPreview
		);
	}

	/// <summary>
	/// The point of the whole feature: a key authenticates a request the same
	/// way a session does.
	/// </summary>
	[Fact]
	public async Task An_issued_key_authenticates_like_a_session()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var issued = await CreateKeyAsync(client, session);

		var response = await SendAsync(client, HttpMethod.Get, "/auth/me", issued.Secret);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public async Task Revoking_a_key_stops_it_on_the_next_request()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var issued = await CreateKeyAsync(client, session);

		Assert.Equal(
			HttpStatusCode.OK,
			(await SendAsync(client, HttpMethod.Get, "/auth/me", issued.Secret)).StatusCode
		);

		var revoke = await SendAsync(
			client,
			HttpMethod.Post,
			$"/api-keys/{issued.Key.Id}/revoke",
			session
		);
		Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);

		var after = await SendAsync(client, HttpMethod.Get, "/auth/me", issued.Secret);
		Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
	}

	[Fact]
	public async Task Managing_keys_requires_a_credential()
	{
		var client = factory.CreateClient();

		var response = await client.GetAsync("/api-keys");

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	/// <summary>
	/// A key id must never be enough to reach a key: it has to belong to the
	/// caller. Otherwise guessing an id revokes someone else's integration.
	/// </summary>
	[Fact]
	public async Task One_user_cannot_revoke_another_users_key()
	{
		var client = factory.CreateClient();
		var victimSession = await SignedInSessionAsync(client, factory);
		var victimKey = await CreateKeyAsync(client, victimSession);

		var attackerSession = await SignedInSessionAsync(client, factory);
		var attempt = await SendAsync(
			client,
			HttpMethod.Post,
			$"/api-keys/{victimKey.Key.Id}/revoke",
			attackerSession
		);

		Assert.Equal(HttpStatusCode.NotFound, attempt.StatusCode);

		var stillWorks = await SendAsync(client, HttpMethod.Get, "/auth/me", victimKey.Secret);
		Assert.Equal(HttpStatusCode.OK, stillWorks.StatusCode);
	}

	[Fact]
	public async Task Listing_shows_only_the_callers_own_keys()
	{
		var client = factory.CreateClient();
		var mine = await SignedInSessionAsync(client, factory);
		await CreateKeyAsync(client, mine);

		var theirs = await SignedInSessionAsync(client, factory);
		await CreateKeyAsync(client, theirs);

		var listed = await SendAsync(client, HttpMethod.Get, "/api-keys", mine);
		var keys = await listed.Content.ReadFromJsonAsync<List<KeyPayload>>();

		Assert.Single(keys!);
	}

	private static async Task<IssuedKeyPayload> CreateKeyAsync(HttpClient client, string session)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new
			{
				name = "Deploy script",
				scopes = (string[]?)null,
				expiresAt = (DateTimeOffset?)null,
			}
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<IssuedKeyPayload>())!;
	}

	private sealed record KeyPayload(Guid Id, string Name, string KeyPreview);

	private sealed record IssuedKeyPayload(KeyPayload Key, string Secret);
}
