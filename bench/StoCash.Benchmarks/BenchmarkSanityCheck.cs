namespace StoCash.Benchmarks;

/// <summary>
/// Asserts that each benchmark reaches the branch its name claims, before
/// anyone reads a number off it.
///
/// This is the failure a benchmark cannot report on its own: if the seeded
/// data does not actually make "tokenless, ranked" rank anything, or an
/// "UPDATE" benchmark never writes, the harness still produces a clean timing
/// — of the wrong code. Run with `-- --check`. One partial per benchmark
/// group, so adding a group adds a file here rather than growing this one.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	public static async Task<int> RunAsync()
	{
		var failures = 0;

		failures += await CheckReconciliationAsync();
		failures += await CheckAuthenticationAsync();
		failures += await CheckIngestionAsync();
		failures += await CheckRelayAsync();
		failures += await CheckHtmlAsync();
		failures += CheckConfigured();
		failures += await CheckPayerPageAsync();
		failures += CheckJson();

		Console.WriteLine(
			failures == 0
				? "every benchmark reaches the branch it claims"
				: $"{failures} benchmark(s) measure the wrong branch"
		);

		return failures;
	}

	/// <summary>One line per assertion, and the number to add to the failure count.</summary>
	private static int Report(bool ok, string what, string observed)
	{
		Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what, -52} -> {observed}");
		return ok ? 0 : 1;
	}
}
