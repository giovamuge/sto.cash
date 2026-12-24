namespace StoCash.Domain.Tests;

/// <summary>A test payment's outcome is chosen, and only a test payment's.</summary>
public class PaymentTestModeTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment Create(bool test)
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			10m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromHours(1),
			callbackUrl: "https://example.com/hook"
		);
		if (test)
		{
			payment.MarkAsTest();
		}

		return payment;
	}

	[Fact]
	public void A_live_payment_cannot_be_simulated() =>
		Assert.Throws<InvalidOperationException>(() =>
			Create(test: false).Simulate(PaymentEventType.Paid, Now)
		);

	[Theory]
	[InlineData(PaymentEventType.Paid, PaymentStatus.Paid)]
	[InlineData(PaymentEventType.NeedsReview, PaymentStatus.NeedsReview)]
	[InlineData(PaymentEventType.Expired, PaymentStatus.Expired)]
	public void Each_outcome_takes_its_transition_and_owes_its_event(
		PaymentEventType outcome,
		PaymentStatus status
	)
	{
		var payment = Create(test: true);

		Assert.True(payment.Simulate(outcome, Now));
		Assert.Equal(status, payment.Status);
		Assert.Equal(outcome, payment.CallbackEvent);
	}

	[Fact]
	public void A_settled_test_payment_does_not_move_again()
	{
		var payment = Create(test: true);
		payment.Simulate(PaymentEventType.Paid, Now);

		Assert.False(payment.Simulate(PaymentEventType.Expired, Now));
		Assert.False(payment.Simulate(PaymentEventType.NeedsReview, Now));
		Assert.Equal(PaymentStatus.Paid, payment.Status);
	}

	[Fact]
	public void A_test_key_is_recognisable_and_its_preview_tells_keys_apart()
	{
		var issued = ApiClient.Issue(Guid.NewGuid(), "Sandbox", null, Now, isTest: true);

		Assert.StartsWith(
			CredentialToken.TestApiKeyPrefix,
			issued.Secret,
			StringComparison.Ordinal
		);
		Assert.True(issued.Client.IsTest);
		Assert.Equal(12, issued.Client.KeyPreview.Length);
		Assert.StartsWith(issued.Client.KeyPreview, issued.Secret, StringComparison.Ordinal);
	}
}
