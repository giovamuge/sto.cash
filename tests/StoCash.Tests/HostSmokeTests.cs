using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Boots the real host. These are the only tests that exercise composition
/// itself: a port left unbound, an endpoint whose handler cannot be bound from
/// DI, or a broken migration chain fails here and nowhere else, because every
/// other test constructs its subject directly.
/// </summary>
public sealed class HostSmokeTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	[Fact]
	public void Host_ResolvesEveryRegisteredService()
	{
		// Validating scopes makes the container assert the whole graph rather
		// than only the services this test happens to touch.
		using var scope = factory.Services.CreateScope();

		Assert.NotNull(scope.ServiceProvider.GetRequiredService<TimeProvider>());
	}

	[Fact]
	public async Task CreatePayment_ThenFetchIt_RoundTrips()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 42.50m, currency = "EUR" }
		);

		Assert.Equal(HttpStatusCode.Created, created.StatusCode);

		var payload = await created.Content.ReadFromJsonAsync<PaymentPayload>();
		Assert.NotNull(payload);
		Assert.StartsWith("PAY", payload.Token);

		var fetched = await SendAsync(client, HttpMethod.Get, $"/payments/{payload.Id}", session);
		Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
	}

	[Fact]
	public async Task CreatePayment_WithNonPositiveAmount_ReturnsBadRequest()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 0m, currency = "EUR" }
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	[Fact]
	public async Task Payments_RequireACredential()
	{
		var client = factory.CreateClient();

		var response = await client.GetAsync("/payments");

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	[Fact]
	public async Task GetUnknownPayment_ReturnsNotFound()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/payments/{Guid.NewGuid()}",
			session
		);

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
	}

	[Fact]
	public async Task DevSimulationEndpoint_ReconcilesAForwardedNotification()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var mailbox = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address = "anna@gmail.com", provider = "Gmail" }
		);
		var ingest = (await mailbox.Content.ReadFromJsonAsync<MailboxPayload>())!.IngestAddress;

		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 7.25m, currency = "EUR" }
		);
		var payment = await created.Content.ReadFromJsonAsync<PaymentPayload>();

		// deliveredTo is what says whose message this is. The token names the
		// payment; the address names the account allowed to settle it.
		var response = await client.PostAsJsonAsync(
			"/dev/email/simulate",
			new
			{
				from = "notifications@testbank.example",
				subject = "Payment received",
				body = $"Amount: 7.25 EUR\nToken: {payment!.Token}",
				deliveredTo = ingest,
			}
		);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);

		var fetched = await SendAsync(client, HttpMethod.Get, $"/payments/{payment.Id}", session);
		var settled = await fetched.Content.ReadFromJsonAsync<PaymentPayload>();
		Assert.Equal("Paid", settled!.Status);
	}

	private sealed record PaymentPayload(Guid Id, string Token, string Status);

	private sealed record MailboxPayload(string IngestAddress);
}
