using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace StoCash.Benchmarks;

/// <summary>
/// <c>EmailIngestionPipeline.ProcessAsync</c> end to end — attribution, source
/// match, template load, parse, reconcile, settle, inbox record — for a batch
/// of messages on one DbContext, by how many tenants the database holds.
///
/// Every message settles a payment, so every message ends in a SaveChanges, and
/// SaveChanges walks everything the context is tracking: the scope load put
/// two entities per tenant there before the first message, and each processed
/// message adds its own. If cost per message rises with tenants or with batch
/// size, that is the context, not the message.
///
/// The scope is loaded in the iteration setup, outside the measurement
/// (<see cref="ScopeLoadBenchmarks"/> measures it), but left tracked — a cycle
/// starts in that state. Logging is a no-op logger, which understates the cost
/// of formatting log lines.
/// </summary>
[MemoryDiagnoser]
[Config(typeof(Config))]
public class IngestionBenchmarks
{
	private sealed class Config : ManualConfig
	{
		public Config() => AddJob(SingleInvocationJob.Create(warmupCount: 30, iterationCount: 25));
	}

	private IngestionFixture _fixture = null!;
	private NotificationSourceScope _scope = null!;

	[Params(1, 100, 1000)]
	public int Tenants { get; set; }

	[Params(1, 50)]
	public int Batch { get; set; }

	internal IngestionFixture Fixture => _fixture;

	// BenchmarkDotNet setup cannot be async. Blocking here is harmless: a
	// console harness has no synchronization context to deadlock on.
	[IterationSetup]
	public void Seed()
	{
		_fixture = new IngestionFixture(Tenants, Batch);
		_scope = _fixture.Resolver.LoadScopeAsync().GetAwaiter().GetResult();
	}

	[IterationCleanup]
	public void Drop() => _fixture.Dispose();

	/// <returns>How many messages settled a payment.</returns>
	[Benchmark(Description = "ProcessAsync over the batch, one DbContext")]
	public async Task<int> ProcessBatch()
	{
		var settled = 0;
		foreach (var message in _fixture.Messages)
		{
			var result = await _fixture.Pipeline.ProcessAsync(message, _scope);
			if (result.Reconciliation?.Outcome == ReconciliationOutcome.Matched)
			{
				settled++;
			}
		}

		return settled;
	}
}
