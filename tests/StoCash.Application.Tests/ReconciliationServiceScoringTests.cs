namespace StoCash.Application.Tests;

/// <summary>
/// Two payments a tokenless notification could equally be about, and one extra
/// signal that decides it. Before the signals were ranked together, all of
/// these ended as "ambiguous — ask a human": the amount alone could never
/// separate them.
/// </summary>
public class ReconciliationServiceScoringTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly ReconciliationFixture _fixture = new(
		new PaymentOptions
		{
			Expiration = TimeSpan.FromDays(30),
			FallbackMatchWindow = TimeSpan.FromDays(30),
		}
	);

	private PaymentNotification Tokenless(string? debtor = null) =>
		new("TestBank", null, 42.50m, "EUR", null, debtor, _fixture.Now);

	[Fact]
	public async Task TheCounterpartyDecidesBetweenTwoIdenticalAmounts()
	{
		var wanted = await Create(payerName: "Mario Rossi");
		var other = await Create(payerName: "Anna Bianchi");

		var result = await _fixture.Service.ReconcileAsync(Tokenless("ROSSI MARIO"), Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(wanted.Id, result.PaymentId);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(other.Id));
	}

	[Fact]
	public async Task TheTransactionDateDecidesBetweenTwoIdenticalAmounts()
	{
		var createdAt = _fixture.Now;
		var wanted = await Create();

		_fixture.Time.Advance(TimeSpan.FromDays(3));
		var other = await Create();
		_fixture.Time.Advance(TimeSpan.FromHours(1));

		var notification = Tokenless() with { TransactionDate = createdAt };
		var result = await _fixture.Service.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(wanted.Id, result.PaymentId);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(other.Id));
	}

	/// <summary>
	/// The causale holds a token with one character wrong — the exact pattern
	/// rejects it, and rightly so, but as a ranking signal a near miss is still
	/// far more than the other candidate can show.
	/// </summary>
	[Fact]
	public async Task AMistypedTokenInTheCausaleDecidesBetweenTwoIdenticalAmounts()
	{
		var wanted = await Create();
		var other = await Create();

		var mistyped = wanted.Token[..^1] + (wanted.Token[^1] == '2' ? '3' : '2');
		var notification = Tokenless() with { Reference = $"Pagamento {mistyped}" };

		var result = await _fixture.Service.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(wanted.Id, result.PaymentId);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(other.Id));
	}

	[Fact]
	public async Task NothingDecidesBetweenTwoTrulyIdenticalPayments()
	{
		var first = await Create();
		var second = await Create();

		var result = await _fixture.Service.ReconcileAsync(Tokenless("Mario Rossi"), Owner);

		Assert.Equal(ReconciliationOutcome.Ambiguous, result.Outcome);
		Assert.Equal(PaymentStatus.NeedsReview, await _fixture.StatusOf(first.Id));
		Assert.Equal(PaymentStatus.NeedsReview, await _fixture.StatusOf(second.Id));
	}

	private Task<Payment> Create(string? payerName = null) =>
		_fixture.Payments.CreateAsync(Owner, 42.50m, "EUR", payerName: payerName);

	public void Dispose() => _fixture.Dispose();
}
