using System.Diagnostics;

namespace StoCash.Benchmarks;

/// <summary>
/// The HTML benchmarks claim two things: that the realistic input is about
/// 100 KB of real markup with a transaction in it, and that the hostile ones
/// are the shape that was once quadratic and now cost what their length does.
/// So each input is checked for its shape, each must still yield the amount
/// and token written before the junk, and the hostile ones must finish inside
/// a bound a quadratic pass would miss by orders of magnitude.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	private static readonly TimeSpan HostileBound = TimeSpan.FromSeconds(2);

	private static async Task<int> CheckHtmlAsync()
	{
		var failures = 0;

		foreach (var input in Enum.GetValues<HtmlInput>())
		{
			var benchmarks = new HtmlBenchmarks { Input = input };
			benchmarks.Setup();
			var html = benchmarks.Html;

			var shaped = input switch
			{
				HtmlInput.UnclosedStyles => Count(html, "<style") >= SampleHtml.HostileRepeats
					&& !html.Contains("</style", StringComparison.Ordinal),
				HtmlInput.BareAngleBrackets => Count(html, "<<<<") > 0
					&& html.Length > 10 * SampleHtml.HostileRepeats,
				_ => html.Length is > 90_000 and < 130_000
					&& html.Contains("</style>", StringComparison.Ordinal),
			};

			// Off the calling thread, so a pass that has gone quadratic is reported
			// as a failure after the bound instead of hanging the check.
			var watch = Stopwatch.StartNew();
			var work = Task.Run(() => (Text: benchmarks.ToPlainText(), Parsed: benchmarks.Parse()));
			var finished =
				await Task.WhenAny(work, Task.Delay(HostileBound)) == work
				|| input == HtmlInput.Notification;
			var (text, notification) = finished ? await work : (string.Empty, null);
			watch.Stop();

			var readable =
				text.Contains("Importo: 42,50 EUR", StringComparison.Ordinal)
				&& notification is { Amount: 42.50m, Token: "PAYX7K29Q4M" };
			var inTime =
				finished && (input == HtmlInput.Notification || watch.Elapsed < HostileBound);

			failures += Report(
				shaped && readable && inTime,
				$"html, {input} ({html.Length:N0} chars)",
				$"shaped: {shaped}, still readable: {readable}, {(finished ? $"{watch.ElapsedMilliseconds} ms" : $"not finished in {HostileBound.TotalSeconds:0} s")}"
			);
		}

		return failures;
	}

	private static int Count(string text, string value) => text.Split(value).Length - 1;
}
