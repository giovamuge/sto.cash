using StoCash.Email.Inbound;

namespace StoCash.Benchmarks;

/// <summary>
/// The relay benchmarks only mean something if the message is the size they
/// are named for, the signature really holds over what the buffering mirror
/// produces (else "all three" quietly stops after the second), and the PDF
/// really has a text layer to read.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	private static async Task<int> CheckRelayAsync()
	{
		var failures = 0;

		foreach (var size in new[] { 100_000, 1_000_000, 25_000_000 })
		{
			var benchmarks = new RelayIntakeBenchmarks { MessageBytes = size };
			benchmarks.Setup();

			var drift = Math.Abs(benchmarks.Raw.Length - size) / (double)size;
			failures += Report(
				drift < 0.03,
				$"relay message, {size:N0} bytes requested",
				$"{benchmarks.Raw.Length:N0} bytes built"
			);

			var verdict = benchmarks.Verify();
			var mime = await benchmarks.Intake();
			var attachments = mime?.Attachments.Count() ?? 0;
			failures += Report(
				verdict == RelaySignatureCheck.Valid
					&& attachments == 1
					&& mime!.TextBody?.Contains("Importo: 42,50 EUR", StringComparison.Ordinal)
						== true,
				$"relay intake, {size:N0} bytes",
				$"signature {verdict}, {attachments} attachment loaded"
			);
		}

		var pdf = new PdfBenchmarks();
		pdf.Setup();

		var text = pdf.Extract();
		var (texts, unreadable) = await pdf.FromMime();
		failures += Report(
			text is not null
				&& text.Contains("PAYX7K29Q4M", StringComparison.Ordinal)
				&& texts is [var single]
				&& single.Contains("PAYX7K29Q4M", StringComparison.Ordinal)
				&& unreadable == 0,
			"PDF contabile text layer is read",
			$"{text?.Length ?? 0} chars direct, {texts.Count} text(s) via MIME, {unreadable} unreadable"
		);

		return failures;
	}
}
