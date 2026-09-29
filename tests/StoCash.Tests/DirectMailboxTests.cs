using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

public sealed class DirectMailboxTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task A_Gmail_address_gets_its_host_and_where_to_make_an_app_password()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client);

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			"/connected-mailboxes/direct/preset?address=anna@gmail.com",
			session
		);
		var preset = (await response.Content.ReadFromJsonAsync<PresetPayload>())!;

		Assert.Equal("imap.gmail.com", preset.Host);
		Assert.StartsWith("https://myaccount.google.com/", preset.AppPasswordHelp);
	}

	/// <summary>No key means nowhere safe to keep a password, so nothing is kept.</summary>
	[Fact]
	public async Task Without_an_encryption_key_direct_connection_is_off()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes/direct",
			session,
			new { address = "anna@gmail.com", password = "abcd efgh ijkl mnop" }
		);

		Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
	}

	private sealed record PresetPayload(string? Host, string? AppPasswordHelp);
}
