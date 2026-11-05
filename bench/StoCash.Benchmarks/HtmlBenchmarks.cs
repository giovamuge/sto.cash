using BenchmarkDotNet.Attributes;
using StoCash.Email.Parsing.Text;

namespace StoCash.Benchmarks;

public enum HtmlInput
{
	/// <summary>A realistic ~100 KB bank notification.</summary>
	Notification,

	/// <summary>Ten thousand <c>&lt;style&gt;</c> with no closing tag.</summary>
	UnclosedStyles,

	/// <summary>A hundred thousand <c>&lt;</c> with no <c>&gt;</c>.</summary>
	BareAngleBrackets,
}

/// <summary>
/// Flattening HTML, and the whole parse that starts with it, on a notification
/// the size a marketing-heavy bank really sends and on markup chosen to make
/// the old patterns quadratic. The hostile inputs pin the Phase 0 fix: they
/// must cost about what their length costs, not its square.
/// </summary>
[MemoryDiagnoser]
public class HtmlBenchmarks
{
	private SemanticEmailParser _parser = null!;
	private string _html = string.Empty;
	private EmailMessage _message = null!;

	[ParamsAllValues]
	public HtmlInput Input { get; set; }

	internal string Html => _html;

	[GlobalSetup]
	public void Setup()
	{
		var options = TestOptions.SemanticParsing();
		_parser = new SemanticEmailParser(
			new DeterministicEmailParser(),
			new TransactionInterpreter(options),
			options
		);

		_html = Input switch
		{
			HtmlInput.UnclosedStyles => SampleHtml.UnclosedStyles(),
			HtmlInput.BareAngleBrackets => SampleHtml.BareAngleBrackets(),
			_ => SampleHtml.Notification(),
		};
		_message = SampleNotifications.Message(_html);
	}

	[Benchmark(Baseline = true, Description = "PlainTextExtractor.ToPlainText")]
	public string ToPlainText() => PlainTextExtractor.ToPlainText(_html);

	[Benchmark(Description = "SemanticEmailParser.Parse (flatten, then both passes)")]
	public PaymentNotification? Parse() => _parser.Parse(_message);
}
