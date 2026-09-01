using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;

namespace StoCash.Benchmarks;

/// <summary>
/// Matching one notification against the payments it could be about, database
/// included.
///
/// The parameter is how many pending payments of that account share the
/// notification's amount — the thing the tokenless path has to rank. The token
/// path is measured against the same parameter on purpose: it is an indexed
/// lookup of a globally unique value, so it should stay flat while the other
/// two grow, and a benchmark that only ever ran with one payment would not
/// show that.
/// </summary>
[MemoryDiagnoser]
[Config(typeof(Config))]
public class ReconciliationBenchmarks
{
	/// <summary>
	/// One invocation per iteration, so the fixture can be rebuilt between
	/// them: settling a payment twice measures the AlreadyPaid path instead.
	/// </summary>
	private sealed class Config : ManualConfig
	{
		public Config() =>
			AddJob(
				Job.Default.WithStrategy(RunStrategy.Monitoring)
					.WithWarmupCount(5)
					.WithIterationCount(100)
					.WithInvocationCount(1)
					.WithUnrollFactor(1)
			);
	}

	private ReconciliationFixture _fixture = null!;

	[Params(1, 10, 100)]
	public int PendingPayments { get; set; }

	[IterationSetup]
	public void Seed() => _fixture = new ReconciliationFixture(PendingPayments);

	[IterationCleanup]
	public void Drop() => _fixture.Dispose();

	private PaymentNotification Notification(string? token, string? counterparty) =>
		new("Banca", token, 42.50m, "EUR", null, counterparty, SampleNotifications.ReceivedAt)
		{
			Kind = TransactionKind.Credit,
		};

	[Benchmark(Baseline = true, Description = "token match")]
	public Task<ReconciliationResult> ByToken() =>
		_fixture.Service.ReconcileAsync(
			Notification(_fixture.MatchedToken, null),
			ReconciliationFixture.Owner
		);

	[Benchmark(Description = "tokenless, ranked to a single winner")]
	public Task<ReconciliationResult> TokenlessRanked() =>
		_fixture.Service.ReconcileAsync(
			Notification(null, "ROSSI MARIO"),
			ReconciliationFixture.Owner
		);

	[Benchmark(Description = "tokenless, ambiguous (all flagged for review)")]
	public Task<ReconciliationResult> TokenlessAmbiguous() =>
		_fixture.Service.ReconcileAsync(Notification(null, null), ReconciliationFixture.Owner);
}
