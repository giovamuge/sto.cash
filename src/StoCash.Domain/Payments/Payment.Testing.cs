namespace StoCash.Domain.Payments;

/// <summary>
/// A test payment, created with a test-mode API key so an integration can be
/// built without real money. No bank notification ever settles one — the
/// database leaves test payments out of everything but the test key's own
/// reads — so its outcome is chosen by the integrator instead, through
/// <see cref="Simulate"/>, and its events are delivered like any other.
/// </summary>
public sealed partial class Payment
{
	public bool IsTest { get; private set; }

	/// <summary>Set once, at creation, before the payment is saved.</summary>
	public void MarkAsTest() => IsTest = true;

	/// <summary>
	/// Moves a test payment as if <paramref name="outcome"/> had happened, by
	/// the same transitions a real one takes, so it queues the same event.
	/// False when the payment cannot reach that outcome from where it is.
	/// </summary>
	/// <exception cref="InvalidOperationException">A live payment: its outcome is the bank's to decide.</exception>
	public bool Simulate(PaymentEventType outcome, DateTimeOffset now)
	{
		if (!IsTest)
		{
			throw new InvalidOperationException("Only a test payment's outcome can be simulated.");
		}

		return outcome switch
		{
			PaymentEventType.Paid => MarkPaidManually(now),
			PaymentEventType.NeedsReview => Status == PaymentStatus.Pending && FlagForReview(now),
			PaymentEventType.Expired => ExpireForTest(now),
			_ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
		};
	}

	private bool ExpireForTest(DateTimeOffset now)
	{
		if (Status is not (PaymentStatus.Pending or PaymentStatus.NeedsReview))
		{
			return false;
		}

		Status = PaymentStatus.Expired;
		QueueCallback(PaymentEventType.Expired, now);
		return true;
	}
}
