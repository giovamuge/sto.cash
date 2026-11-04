using System.Diagnostics;

namespace StoCash.Benchmarks;

/// <summary>
/// The configured benchmarks measure the labels and templates only if the
/// message cannot be read without them, and read with them it must come out
/// right. The first-sight benchmark is a claim about a cache the matcher does
/// not expose, so it is checked by what the claim implies: building a pattern
/// costs several times what reusing one does.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	private const int Calls = 300;

	private static int CheckConfigured()
	{
		var failures = 0;
		var benchmarks = new ConfiguredParsingBenchmarks();
		benchmarks.Setup();

		var generic = benchmarks.Generic();
		failures += Report(
			generic is { Amount: null, Debtor: null },
			"generic patterns cannot read the configured wording",
			$"amount {generic?.Amount?.ToString() ?? "none"}, debtor {generic?.Debtor ?? "none"}"
		);

		var configured = benchmarks.Configured();
		var hybrid = benchmarks.HybridConfigured();
		failures += Report(
			configured is { Amount: 42.50m, Currency: "EUR", Debtor: "Mario Rossi" }
				&& configured.Iban is not null
				&& hybrid is { Amount: 42.50m },
			"labels and the second template read it",
			$"amount {configured?.Amount}, debtor {configured?.Debtor}, iban {configured?.Iban}"
		);

		var compiled = benchmarks.CompileTemplates();
		failures += Report(
			compiled.AmountLabel == "Totale accreditato:" && compiled.TokenLabel is not null,
			"the template compiles to labels",
			$"amount label '{compiled.AmountLabel}', token label '{compiled.TokenLabel}'"
		);

		var cached = Time(() => benchmarks.LabelCached());
		var firstSight = Time(() => benchmarks.LabelFirstSight());
		failures += Report(
			firstSight > cached * 3,
			"a first-sight label builds a pattern",
			$"{firstSight / Calls:F1} us built vs {cached / Calls:F1} us cached"
		);

		// The configured parse reads about a dozen labels. If its patterns were
		// being rebuilt on every call (a full cache does that), it would cost a
		// dozen times the first-sight figure, not a fraction of one.
		var parse = Time(() => benchmarks.Configured() is not null);
		failures += Report(
			parse < firstSight,
			"the configured parse runs from cached patterns",
			$"{parse / Calls:F1} us per parse vs {firstSight / Calls:F1} us for one pattern built"
		);

		return failures;
	}

	/// <returns>Microseconds for <see cref="Calls"/> calls, after one to warm up.</returns>
	private static double Time(Func<bool> call)
	{
		call();
		var watch = Stopwatch.StartNew();
		for (var index = 0; index < Calls; index++)
		{
			call();
		}

		return watch.Elapsed.TotalMicroseconds;
	}
}
