using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace StoCash.Tests;

/// <summary>
/// Boots the real host. These are the only tests that exercise composition
/// itself: a port left unbound, an endpoint whose handler cannot be bound from
/// DI, or a broken migration chain fails here and nowhere else, because every
/// other test constructs its subject directly.
/// </summary>
public sealed class HostSmokeTests : IClassFixture<StoCashHostFactory>
{
	private readonly StoCashHostFactory _factory;

	public HostSmokeTests(StoCashHostFactory factory) => _factory = factory;

	[Fact]
	public void Host_ResolvesEveryRegisteredService()
	{
		// Validating scopes makes the container assert the whole graph rather
		// than only the services this test happens to touch.
		using var scope = _factory.Services.CreateScope();

		Assert.NotNull(scope.ServiceProvider.GetRequiredService<TimeProvider>());
	}

	[Fact]
	public async Task CreatePayment_ThenFetchIt_RoundTrips()
	{
		var client = _factory.CreateClient();

		var created = await client.PostAsJsonAsync(
			"/payments",
			new { amount = 42.50m, currency = "EUR" }
		);

		Assert.Equal(HttpStatusCode.Created, created.StatusCode);

		var payload = await created.Content.ReadFromJsonAsync<PaymentPayload>();
		Assert.NotNull(payload);
		Assert.StartsWith("PAY", payload.Token);

		var fetched = await client.GetAsync($"/payments/{payload.Id}");
		Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
	}

	[Fact]
	public async Task CreatePayment_WithNonPositiveAmount_ReturnsBadRequest()
	{
		var client = _factory.CreateClient();

		var response = await client.PostAsJsonAsync(
			"/payments",
			new { amount = 0m, currency = "EUR" }
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	[Fact]
	public async Task GetUnknownPayment_ReturnsNotFound()
	{
		var client = _factory.CreateClient();

		var response = await client.GetAsync($"/payments/{Guid.NewGuid()}");

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
	}

	[Fact]
	public async Task DevSimulationEndpoint_ReconcilesAForwardedNotification()
	{
		var client = _factory.CreateClient();

		var created = await client.PostAsJsonAsync(
			"/payments",
			new { amount = 7.25m, currency = "EUR" }
		);
		var payment = await created.Content.ReadFromJsonAsync<PaymentPayload>();

		var response = await client.PostAsJsonAsync(
			"/dev/email/simulate",
			new
			{
				from = "notifications@testbank.example",
				subject = "Payment received",
				body = $"Amount: 7.25 EUR\nToken: {payment!.Token}",
			}
		);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);

		var fetched = await client.GetFromJsonAsync<PaymentPayload>($"/payments/{payment.Id}");
		Assert.Equal("Paid", fetched!.Status);
	}

	private sealed record PaymentPayload(Guid Id, string Token, string Status);
}

/// <summary>
/// Runs the app in Development (so the simulation endpoints are mapped)
/// against a throwaway SQLite file, and turns on scope validation so
/// composition faults surface as test failures.
/// </summary>
public sealed class StoCashHostFactory : WebApplicationFactory<Program>, IDisposable
{
	private readonly string _databasePath = Path.Combine(
		Path.GetTempPath(),
		$"stocash-tests-{Guid.NewGuid():N}.db"
	);

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment(Environments.Development);
		builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
		builder.UseSetting("Email:Imap:Enabled", "false");
		builder.UseSetting("Email:Smtp:Enabled", "false");

		builder.ConfigureServices(services =>
			services.Configure<ServiceProviderOptions>(options =>
			{
				options.ValidateScopes = true;
				options.ValidateOnBuild = true;
			})
		);
	}

	protected override void Dispose(bool disposing)
	{
		base.Dispose(disposing);

		if (disposing && File.Exists(_databasePath))
		{
			File.Delete(_databasePath);
		}
	}
}
