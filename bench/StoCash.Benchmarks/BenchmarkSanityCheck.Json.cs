using System.Text;

namespace StoCash.Benchmarks;

/// <summary>
/// Reflection and source generation are only comparable if they write the same
/// document: same bytes, enums as strings, camelCase names. Otherwise one of
/// them is faster at saying something different.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	private static int CheckJson()
	{
		var benchmarks = new JsonBenchmarks();
		benchmarks.Setup();

		benchmarks.Reflection();
		var reflection = benchmarks.Written.ToArray();
		benchmarks.SourceGenerated();
		var generated = benchmarks.Written.ToArray();

		var text = Encoding.UTF8.GetString(generated);
		var shaped =
			text.Contains("\"status\":\"Paid\"", StringComparison.Ordinal)
			&& text.Contains("\"expectedPayerIban\":", StringComparison.Ordinal);

		return Report(
			reflection.AsSpan().SequenceEqual(generated) && shaped,
			"reflection and source generation write the same JSON",
			$"{reflection.Length:N0} bytes vs {generated.Length:N0}, string enums and camelCase: {shaped}"
		);
	}
}
