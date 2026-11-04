using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;

namespace StoCash.Benchmarks;

/// <summary>
/// The job for work that cannot be repeated: settling a payment twice measures
/// the AlreadyPaid path, so each iteration is one invocation and the fixture is
/// rebuilt between them. Noisy by construction — read medians, and trust the
/// allocation column more than the time column.
/// </summary>
internal static class SingleInvocationJob
{
	public static Job Create(int warmupCount, int iterationCount) =>
		Job
			.Default.WithStrategy(RunStrategy.Monitoring)
			.WithWarmupCount(warmupCount)
			.WithIterationCount(iterationCount)
			.WithInvocationCount(1)
			.WithUnrollFactor(1);
}
