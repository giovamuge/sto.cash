using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace StoCash.Benchmarks;

/// <summary>
/// What a worker tick pays before its first message: <c>LoadScopeAsync</c>
/// reads every mailbox and every source of every tenant, so it is proportional
/// to the number of tenants whatever arrived, and leaves all of them tracked.
/// </summary>
[MemoryDiagnoser]
[Config(typeof(Config))]
public class ScopeLoadBenchmarks
{
	private sealed class Config : ManualConfig
	{
		public Config() => AddJob(SingleInvocationJob.Create(warmupCount: 30, iterationCount: 25));
	}

	private IngestionFixture _fixture = null!;

	[Params(1, 100, 1000)]
	public int Tenants { get; set; }

	internal IngestionFixture Fixture => _fixture;

	[IterationSetup]
	public void Seed() => _fixture = new IngestionFixture(Tenants, messages: 1);

	[IterationCleanup]
	public void Drop() => _fixture.Dispose();

	[Benchmark(Description = "LoadScopeAsync (every mailbox and source)")]
	public Task<NotificationSourceScope> LoadScope() => _fixture.Resolver.LoadScopeAsync();
}
