using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using StoCash.Application.Abstractions;
using StoCash.TestSupport;

namespace StoCash.Tests;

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

	/// <summary>
	/// Outbound mail is captured rather than sent, so a test can read the link
	/// that would have been emailed — the only way to exercise a verification
	/// flow end to end.
	/// </summary>
	public FakeEmailSender Emails { get; } = new();

	public const string IngestDomain = "in.test.sto.cash";

	/// <summary>What the inbound relay signs with; see InboundRelayTests.</summary>
	public const string RelaySecret = "test-relay-secret";

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment(Environments.Development);
		builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
		builder.UseSetting("Email:Imap:Enabled", "false");
		builder.UseSetting("Email:Smtp:Enabled", "false");

		// Cloud is what the ingest address exists for, and the smoke tests are
		// the only place composition itself is exercised — so the host boots in
		// the mode that actually wires it.
		builder.UseSetting("Deployment:Mode", "Cloud");
		builder.UseSetting("Ingest:Domain", IngestDomain);
		builder.UseSetting("Ingest:ServerKey", "test-ingest-server-key");
		builder.UseSetting("Ingest:RelaySecret", RelaySecret);

		// Every test client has the same (empty) address, so the whole suite
		// would share one bucket. EdgeTests lowers the limit to test it.
		builder.UseSetting("RateLimits:AuthPerMinute", "100000");
		builder.UseSetting("RateLimits:PublicPaymentPerMinute", "100000");
		builder.UseSetting("RateLimits:ProfileUnlockPerMinute", "100000");
		builder.UseSetting("RateLimits:CodeCheckoutPerMinute", "100000");
		builder.UseSetting("RateLimits:OAuthPerMinute", "100000");

		builder.ConfigureServices(services =>
		{
			services.Configure<ServiceProviderOptions>(options =>
			{
				options.ValidateScopes = true;
				options.ValidateOnBuild = true;
			});

			services.RemoveAll<IEmailSender>();
			services.AddSingleton<IEmailSender>(Emails);
		});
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
