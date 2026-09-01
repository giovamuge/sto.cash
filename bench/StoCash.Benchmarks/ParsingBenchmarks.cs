using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Options;

namespace StoCash.Benchmarks;

/// <summary>
/// What it costs to read one notification.
///
/// The deterministic parser is the baseline on purpose: the ratio column is
/// the answer to the only question that matters here — what understanding the
/// message costs over matching a pattern in it — and it is measured on the
/// same message, not on a favourable one.
/// </summary>
[MemoryDiagnoser]
public class ParsingBenchmarks
{
	private readonly DeterministicEmailParser _deterministic = new();
	private SemanticEmailParser _semantic = null!;

	private EmailMessage _short = null!;
	private EmailMessage _realistic = null!;
	private EmailMessage _html = null!;
	private EmailMessage _withAttachment = null!;

	[GlobalSetup]
	public void Setup()
	{
		var options = Options.Create(new SemanticParsingOptions());
		_semantic = new SemanticEmailParser(
			_deterministic,
			new TransactionInterpreter(options),
			options
		);

		_short = SampleNotifications.Message(SampleNotifications.Short);
		_realistic = SampleNotifications.Message(SampleNotifications.Realistic);
		_html = SampleNotifications.Message(SampleNotifications.Html);
		_withAttachment = SampleNotifications.Message(
			SampleNotifications.Realistic,
			SampleNotifications.AttachmentText
		);
	}

	[Benchmark(Baseline = true, Description = "deterministic only, realistic body")]
	public PaymentNotification? Deterministic() => _deterministic.Parse(_realistic);

	[Benchmark(Description = "hybrid, realistic body")]
	public PaymentNotification? Hybrid() => _semantic.Parse(_realistic);

	[Benchmark(Description = "hybrid, one-line body")]
	public PaymentNotification? HybridShort() => _semantic.Parse(_short);

	[Benchmark(Description = "hybrid, HTML body")]
	public PaymentNotification? HybridHtml() => _semantic.Parse(_html);

	[Benchmark(Description = "hybrid, body + PDF contabile text")]
	public PaymentNotification? HybridWithAttachment() => _semantic.Parse(_withAttachment);
}
