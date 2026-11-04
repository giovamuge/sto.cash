namespace StoCash.Benchmarks;

internal static partial class BenchmarkSanityCheck
{
	private static async Task<int> CheckReconciliationAsync()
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
			return Report(outcome == expected, what, outcome.ToString());
		}
		finally
		{
			benchmarks.Drop();
		}
	}
}
