using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Options;

namespace StoCash.Benchmarks;

/// <summary>
/// The cost paid once per process, which for the ingestion worker means once
/// per tick: it runs as `docker run --rm` from a systemd timer, so it never
/// amortises anything across runs.
///
/// This is the number that decides whether a model belongs here at all. It is
/// also the number a downloaded transformer would multiply by two orders of
/// magnitude, which is why the classifier is built from a corpus in the
/// repository instead.
/// </summary>
[MemoryDiagnoser]
public class InterpreterBenchmarks
{
	private static readonly IOptions<SemanticParsingOptions> Options =
		Microsoft.Extensions.Options.Options.Create(new SemanticParsingOptions());

	private TransactionInterpreter _warm = null!;

	[GlobalSetup]
	public void Setup() => _warm = new TransactionInterpreter(Options);

	[Benchmark(Description = "train the classifiers (once per process)")]
	public TransactionInterpreter Train() => new(Options);

	/// <summary>Training plus the first message, which is what a worker tick really pays.</summary>
	[Benchmark(Description = "cold start: train + first notification")]
	public TransactionInterpretation ColdStart() =>
		new TransactionInterpreter(Options).Interpret(SampleNotifications.Realistic);

	[Benchmark(Baseline = true, Description = "interpret, classifiers already trained")]
	public TransactionInterpretation Warm() => _warm.Interpret(SampleNotifications.Realistic);
}
