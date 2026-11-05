using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace StoCash.Benchmarks;

/// <summary>
/// Ranking the candidates of a tokenless notification that carries everything
/// a real one does: IBAN, amount, currency, a causale, the payer's name and a
/// transaction date.
///
/// <see cref="ReconciliationBenchmarks"/> cannot show the scorer's own cost:
/// its candidates have no IBAN and its notification has no causale, so most
/// signals are skipped. Here every signal is live and the causale holds a token
/// that agrees with exactly one payment, so the ranking ends in a single winner
/// and the figure is the search plus the scoring, not a write-back of every
/// candidate. The scorer is internal and has no seam, so it is driven through
/// the same <c>ReconciliationService</c> path production uses; the database
/// round trip is in the time, and the allocation column is the sturdier signal.
/// </summary>
[MemoryDiagnoser]
[Config(typeof(Config))]
public class ScorerBenchmarks
{
	private sealed class Config : ManualConfig
	{
		public Config() => AddJob(SingleInvocationJob.Create(warmupCount: 60, iterationCount: 100));
	}

	private ReconciliationFixture _fixture = null!;

	[Params(1, 10, 100)]
	public int Candidates { get; set; }

	[IterationSetup]
	public void Seed() => _fixture = new ReconciliationFixture(Candidates, withPayerDetails: true);

	[IterationCleanup]
	public void Drop() => _fixture.Dispose();

	[Benchmark(Description = "tokenless, every signal live, ranked to a single winner")]
	public Task<ReconciliationResult> Ranked() =>
		_fixture.Service.ReconcileAsync(
			new PaymentNotification(
				"Banca",
				null,
				42.50m,
				"EUR",
				ReconciliationFixture.MatchedIban,
				"ROSSI MARIO",
				SampleNotifications.ReceivedAt
			)
			{
				Kind = TransactionKind.Credit,
				Reference =
					$"BONIFICO ISTANTANEO CAUSALE {_fixture.MatchedToken} AFFITTO MARZO QUOTA 1/12",
				TransactionDate = SampleNotifications.ReceivedAt.AddMinutes(-30),
			},
			ReconciliationFixture.Owner
		);
}
