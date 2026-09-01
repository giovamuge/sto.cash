namespace StoCash.Benchmarks;

/// <summary>
/// Asserts that each reconciliation benchmark reaches the branch its name
/// claims, before anyone reads a number off it.
///
/// This is the failure a benchmark cannot report on its own: if the seeded
/// data does not actually make "tokenless, ranked" rank anything, the harness
/// still produces a clean timing — of the wrong code. Run with `-- --check`.
/// </summary>
internal static class BenchmarkSanityCheck
{
	public static async Task<int> RunAsync()
	{
		var failures = 0;

		foreach (var pending in new[] { 1, 10, 100 })
		{
			var benchmarks = new ReconciliationBenchmarks { PendingPayments = pending };
			failures += await CheckAsync(
				benchmarks,
				$"token match, {pending} pending",
				b => b.ByToken(),
				ReconciliationOutcome.Matched
			);
			failures += await CheckAsync(
				benchmarks,
				$"tokenless ranked, {pending} pending",
				b => b.TokenlessRanked(),
				ReconciliationOutcome.Matched
			);
			failures += await CheckAsync(
				benchmarks,
				$"tokenless ambiguous, {pending} pending",
				b => b.TokenlessAmbiguous(),
				pending == 1 ? ReconciliationOutcome.Matched : ReconciliationOutcome.Ambiguous
			);
		}

		Console.WriteLine(
			failures == 0
				? "every benchmark reaches the branch it claims"
				: $"{failures} benchmark(s) measure the wrong branch"
		);

		return failures;
	}

	private static async Task<int> CheckAsync(
		ReconciliationBenchmarks benchmarks,
		string what,
		Func<ReconciliationBenchmarks, Task<ReconciliationResult>> run,
		ReconciliationOutcome expected
	)
	{
		benchmarks.Seed();
		try
		{
			var outcome = (await run(benchmarks)).Outcome;
			var ok = outcome == expected;
			Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what, -38} -> {outcome}");
			return ok ? 0 : 1;
		}
		finally
		{
			benchmarks.Drop();
		}
	}
}
