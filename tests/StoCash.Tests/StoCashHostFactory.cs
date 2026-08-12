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

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment(Environments.Development);
		builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
		builder.UseSetting("Email:Imap:Enabled", "false");
		builder.UseSetting("Email:Smtp:Enabled", "false");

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
