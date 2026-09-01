namespace StoCash.Application.Tests;

/// <summary>
/// Every notification here carries an amount that matches the pending payment
/// exactly. What separates them is what the message says it is — the only
/// thing standing between reconciling a payment and settling one because the
/// bank wrote to say it had refused it.
/// </summary>
public class ReconciliationServiceInterpretationTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly ReconciliationFixture _fixture = new();

	private PaymentNotification Notification(
		TransactionKind kind,
		double kindConfidence,
		string? token = null
	) =>
		new("TestBank", token, 42.50m, "EUR", null, null, _fixture.Now)
		{
			Kind = kind,
			Confidence = new NotificationConfidence(0.8, kindConfidence, 0.9, 0, 0),
		};

	[Fact]
	public async Task AnUnderstoodCredit_SettlesThePayment()
	{
		var payment = await _fixture.Payments.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _fixture.Service.ReconcileAsync(
			Notification(TransactionKind.Credit, 0.9),
			Owner
		);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(PaymentStatus.Paid, await _fixture.StatusOf(payment.Id));
	}

	[Theory]
	[InlineData(TransactionKind.Rejected)]
	[InlineData(TransactionKind.Debit)]
	[InlineData(TransactionKind.Fee)]
	[InlineData(TransactionKind.Refund)]
	public async Task AnEventThatIsNotAnIncomingPayment_AsksInsteadOfSettling(TransactionKind kind)
	{
		var payment = await _fixture.Payments.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _fixture.Service.ReconcileAsync(Notification(kind, 0.9), Owner);

		Assert.Equal(ReconciliationOutcome.ReviewRequired, result.Outcome);
		Assert.Equal(PaymentStatus.NeedsReview, await _fixture.StatusOf(payment.Id));
	}

	/// <summary>
	/// A misread kind must cost a manual confirmation at worst, so it only
	/// blocks when the classification was sure of itself.
	/// </summary>
	[Fact]
	public async Task AWeaklyClassifiedRejection_DoesNotBlockTheMatch()
	{
		var payment = await _fixture.Payments.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _fixture.Service.ReconcileAsync(
			Notification(TransactionKind.Rejected, 0.2),
			Owner
		);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(PaymentStatus.Paid, await _fixture.StatusOf(payment.Id));
	}

	[Fact]
	public async Task ABalanceNotice_TouchesNothingAtAll()
	{
		var payment = await _fixture.Payments.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _fixture.Service.ReconcileAsync(
			Notification(TransactionKind.BalanceUpdate, 0.9),
			Owner
		);

		Assert.Equal(ReconciliationOutcome.NotATransaction, result.Outcome);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(payment.Id));
	}

	/// <summary>
	/// A token names one specific payment, so a message carrying one is never
	/// silently dropped — the strictest verdict available to it is to ask.
	/// </summary>
	[Fact]
	public async Task ATokenInABalanceNotice_IsEscalatedRatherThanIgnored()
	{
		var payment = await _fixture.Payments.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _fixture.Service.ReconcileAsync(
			Notification(TransactionKind.BalanceUpdate, 0.9, payment.Token),
			Owner
		);

		Assert.Equal(ReconciliationOutcome.ReviewRequired, result.Outcome);
		Assert.Equal(PaymentStatus.NeedsReview, await _fixture.StatusOf(payment.Id));
	}

	[Fact]
	public async Task AnInterpretationTooWeakToActOn_AsksInsteadOfSettling()
	{
		var payment = await _fixture.Payments.CreateAsync(Owner, 42.50m, "EUR");

		var notification = Notification(TransactionKind.Credit, 0.2) with
		{
			Confidence = new NotificationConfidence(0.2, 0.2, 0.3, 0, 0),
		};

		var result = await _fixture.Service.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.ReviewRequired, result.Outcome);
		Assert.Equal(PaymentStatus.NeedsReview, await _fixture.StatusOf(payment.Id));
	}

	[Fact]
	public async Task ReplayingARejection_LeavesTheReviewedPaymentWhereItIs()
	{
		var payment = await _fixture.Payments.CreateAsync(Owner, 42.50m, "EUR");
		var notification = Notification(TransactionKind.Rejected, 0.9);

		await _fixture.Service.ReconcileAsync(notification, Owner);
		await _fixture.Service.ReconcileAsync(notification, Owner);

		Assert.Equal(PaymentStatus.NeedsReview, await _fixture.StatusOf(payment.Id));
	}

	public void Dispose() => _fixture.Dispose();
}
