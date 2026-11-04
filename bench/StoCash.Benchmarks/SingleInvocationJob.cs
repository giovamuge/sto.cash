using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;

namespace StoCash.Benchmarks;

/// <summary>
/// The job for work that cannot be repeated: settling a payment twice measures
/// the AlreadyPaid path, so each iteration is one invocation and the fixture is
/// rebuilt between them. Noisy by construction — read medians, and trust the
/// allocation column more than the time column.
///
/// Tiered JIT is kept, with one change. A method is promoted to optimized code
/// only after a 100 ms timer that restarts whenever new code is first jitted,
/// so with one call per iteration the time fell in steps for forty iterations
/// or more: a batch of 50 messages for one tenant took 70 ms and then 37, and a
/// single message at 1000 tenants went from 25 ms to 3.7 ms, and 60 warm-ups
/// still left a late step. `DOTNET_TC_CallCountingDelayMs=0` starts counting
/// at once, so promotion follows 30 calls instead of a timer, and a handful of
/// warm-ups gets to the settled figure.
///
/// Dynamic PGO stays on, because it is what a long-running API runs and it is
/// worth a factor of three on the change-tracker walk. Switching tiering off
/// instead gives a flat series at the wrong level (10 ms where the settled
/// figure is 3.5), the framework then staying at precompiled quality. The
/// settled tier-1 time is what the API pays; a worker that starts fresh on
/// every tick is the cold-start probe (`-- --cold`).
///
/// The per-iteration series is in the JSON export: compare the quarters of the
/// measured iterations before trusting a median.
/// </summary>
internal static class SingleInvocationJob
{
	public static Job Create(int warmupCount, int iterationCount) =>
		Job
			.Default.WithStrategy(RunStrategy.Monitoring)
			.WithWarmupCount(warmupCount)
			.WithIterationCount(iterationCount)
			.WithInvocationCount(1)
			.WithUnrollFactor(1)
			.WithEnvironmentVariable("DOTNET_TC_CallCountingDelayMs", "0");
}
