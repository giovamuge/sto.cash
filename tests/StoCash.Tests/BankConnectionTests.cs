using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The bank connection routes as composed in the real host: not offered
/// without an Enable Banking application, scoped to the owner, and the
/// anonymous callback accepting nothing but a live single-use state.
/// </summary>
public sealed class BankConnectionTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Without_an_application_the_option_is_not_offered()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var banks = await SendAsync(
			client,
			HttpMethod.Get,
			"/bank-connections/institutions?country=IT",
			session
		);
		var authorize = await SendAsync(
			client,
			HttpMethod.Post,
			"/bank-connections/authorize",
			session,
			new { institution = "Intesa Sanpaolo", country = "IT" }
		);
		var list = await SendAsync(client, HttpMethod.Get, "/bank-connections", session);

		Assert.Equal(HttpStatusCode.NotImplemented, banks.StatusCode);
		Assert.Equal(HttpStatusCode.NotImplemented, authorize.StatusCode);
		Assert.Equal(HttpStatusCode.OK, list.StatusCode);
		Assert.Equal("[]", await list.Content.ReadAsStringAsync());
	}

	[Fact]
	public async Task The_list_requires_a_credential() =>
		Assert.Equal(
			HttpStatusCode.Unauthorized,
			(await factory.CreateClient().GetAsync("/bank-connections")).StatusCode
		);

	[Fact]
	public async Task The_callback_refuses_a_state_it_never_issued()
	{
		var client = factory
			.WithWebHostBuilder(builder =>
			{
				builder.UseSetting("EnableBanking:ApplicationId", "app-1");
				builder.UseSetting("EnableBanking:PrivateKey", "unused");
				builder.UseSetting("Security:EncryptionKey", Convert.ToBase64String(new byte[32]));
			})
			.CreateClient();

		var forged = await client.GetAsync("/bank-connections/callback?code=c&state=bc_forged");
		var declined = await client.GetAsync("/bank-connections/callback?error=access_denied");

		Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
		Assert.Equal("invalid_state", (await forged.Content.ReadFromJsonAsync<Callback>())!.Status);
		Assert.Equal("declined", (await declined.Content.ReadFromJsonAsync<Callback>())!.Status);
	}

	[Fact]
	public async Task An_unreachable_bank_service_is_unavailable_not_a_fault()
	{
		using var key = RSA.Create(2048);
		var host = factory.WithWebHostBuilder(builder =>
		{
			builder.UseSetting("EnableBanking:ApplicationId", "app-1");
			builder.UseSetting("EnableBanking:PrivateKey", key.ExportPkcs8PrivateKeyPem());
			// Nothing listens on the discard port.
			builder.UseSetting("EnableBanking:ApiBase", "http://127.0.0.1:9");
			builder.UseSetting("Security:EncryptionKey", Convert.ToBase64String(new byte[32]));
		});
		var client = host.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var banks = await SendAsync(
			client,
			HttpMethod.Get,
			"/bank-connections/institutions?country=IT",
			session
		);

		Assert.Equal(HttpStatusCode.ServiceUnavailable, banks.StatusCode);
		Assert.Contains("bank_unavailable", await banks.Content.ReadAsStringAsync());
	}

	private sealed record Callback(string Status);
}
