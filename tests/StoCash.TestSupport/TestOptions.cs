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
}
