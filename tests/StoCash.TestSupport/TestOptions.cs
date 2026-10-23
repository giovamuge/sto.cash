using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;

namespace StoCash.TestSupport;

/// <summary>
/// The options a service under test needs but the test is not about. Shipping
/// the production defaults from one place means a threshold change shows up as
/// a failing assertion rather than as a dozen tests that were pinned to values
/// nobody updated.
/// </summary>
public static class TestOptions
{
	public static IOptions<ReconciliationOptions> Reconciliation() =>
		Options.Create(new ReconciliationOptions());

	public static IOptions<SemanticParsingOptions> SemanticParsing() =>
		Options.Create(new SemanticParsingOptions());

	/// <summary>
	/// A Cloud deployment's ingest settings. The key is fixed rather than
	/// random so a derived address is reproducible across a test run.
	/// </summary>
	public static IOptions<IngestOptions> Ingest() =>
		Options.Create(
			new IngestOptions { Domain = IngestDomain, ServerKey = "test-ingest-server-key" }
		);

	public const string IngestDomain = "in.test.sto.cash";

	/// <summary>
	/// Cloud by default: it is the mode with the attribution rules, so a test
	/// that does not care gets the strict behaviour rather than the lenient
	/// one.
	/// </summary>
	public static IOptions<DeploymentOptions> Deployment(
		DeploymentMode mode = DeploymentMode.Cloud
	) => Options.Create(new DeploymentOptions { Mode = mode });
}
