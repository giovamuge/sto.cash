using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Options;

namespace StoCash.Benchmarks;

/// <summary>
/// What a worker tick actually pays, measured the only way it can be: once,
/// in a process that has just started.
///
/// BenchmarkDotNet deliberately reports steady state — it warms up until the
/// JIT has compiled everything and the caches are hot, which is the right
/// answer for code that runs in a long-lived process. The ingestion worker is
/// the opposite shape: `docker run --rm` from a systemd timer, so every tick
/// pays JIT and first-call costs and amortises nothing. Reporting the
/// steady-state figure as "startup cost" would understate it by an order of
/// magnitude.
///
/// Run with `-- --cold`; one number per process, so take a median over runs.
/// </summary>
internal static class ColdStartProbe
{
	public static int Run()
	{
		var options = Options.Create(new SemanticParsingOptions());

		var watch = Stopwatch.StartNew();
		var interpreter = new TransactionInterpreter(options);
		var trained = watch.Elapsed;

		var result = interpreter.Interpret(SampleNotifications.Realistic);
		watch.Stop();

		var train = trained.TotalMilliseconds;
		var total = watch.Elapsed.TotalMilliseconds;

		// Invariant formatting: this output is data, and a decimal comma makes
		// it unparsable for whoever collects a run of it.
		Console.WriteLine(
			string.Create(CultureInfo.InvariantCulture, $"{train:F1}\t{total:F1}\t{result.Kind}")
		);

		return result.Amount is null ? 1 : 0;
	}
}
