namespace StoCash.Domain.Tests;

/// <summary>
/// What proved a settlement is recorded on the payment, and the bank's ledger
/// outranks an email without ever creating a second settlement.
/// </summary>
public class PaymentEvidenceTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment Create() =>
		Payment.Create(
			Guid.NewGuid(),
			10m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromHours(1),
			callbackUrl: "https://example.com/hook"
		);

	[Fact]
	public void An_email_settles_with_email_evidence()
	{
		var payment = Create();

		payment.TryMarkPaid(10m, "EUR", Now);

		Assert.Equal(SettlementEvidence.Email, payment.Evidence);
	}

	[Fact]
	public void Settling_by_hand_records_manual_evidence()
	{
		var manual = Create();
		manual.MarkPaidManually(Now);
		var reviewed = Create();
		reviewed.FlagForReview(Now);
		reviewed.ConfirmPaid(Now);

		Assert.Equal(SettlementEvidence.Manual, manual.Evidence);
		Assert.Equal(SettlementEvidence.Manual, reviewed.Evidence);
	}

	[Fact]
	public void The_bank_confirms_an_email_settlement_without_a_second_event()
	{
		var payment = Create();
		payment.TryMarkPaid(10m, "EUR", Now);
		var sequence = payment.CallbackSequence;

		var result = payment.TryMarkPaid(10m, "EUR", Now, SettlementEvidence.Bank);

		Assert.Equal(PaymentMatchResult.AlreadyPaid, result);
		Assert.Equal(SettlementEvidence.Bank, payment.Evidence);
		Assert.Equal(sequence, payment.CallbackSequence);
	}

	[Fact]
	public void The_bank_never_overrides_the_owners_word()
	{
		var payment = Create();
		payment.MarkPaidManually(Now);

		payment.TryMarkPaid(10m, "EUR", Now, SettlementEvidence.Bank);

		Assert.Equal(SettlementEvidence.Manual, payment.Evidence);
	}

	[Fact]
	public void The_bank_settles_what_an_email_left_for_review_but_an_email_does_not()
	{
		var byEmail = Create();
		byEmail.FlagForReview(Now);
		var byBank = Create();
		byBank.FlagForReview(Now);

		Assert.Equal(PaymentMatchResult.NotPending, byEmail.TryMarkPaid(10m, "EUR", Now));
		Assert.Equal(
			PaymentMatchResult.Matched,
			byBank.TryMarkPaid(10m, "EUR", Now, SettlementEvidence.Bank)
		);
		Assert.Equal(PaymentStatus.Paid, byBank.Status);
	}

	[Fact]
	public void The_bank_still_refuses_a_wrong_amount()
	{
		var payment = Create();

		var result = payment.TryMarkPaid(9m, "EUR", Now, SettlementEvidence.Bank);

		Assert.Equal(PaymentMatchResult.AmountMismatch, result);
		Assert.Null(payment.Evidence);
	}
}
