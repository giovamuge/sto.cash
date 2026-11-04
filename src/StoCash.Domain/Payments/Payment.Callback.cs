namespace StoCash.Domain.Payments;

/// <summary>
/// The integrator's callback as a debt the payment carries, separate from the
/// payment's own state on purpose: whether an integrator's server answered says
/// nothing about whether the money arrived, and conflating the two would make a
/// failed HTTP call look like an unpaid payment.
///
/// The debt is created by one thing only — a notification that settled the
/// payment (<see cref="TryMarkPaid"/> returning Matched) — so a payment the
/// owner settled by hand, or one settled before callbacks were queued, owes
/// nothing, and a notification replayed after the fact cannot owe it again.
/// </summary>
public sealed partial class Payment
{
	/// <summary>
	/// How many times delivery is tried before it is given up on. One attempt a
	/// worker run, so a destination that is down for a while is retried and one
	/// that is gone for good is not asked for ever.
	/// </summary>
	public const int MaxCallbackAttempts = 24;

	/// <summary>
	/// Attempts still owed; zero when nothing is owed — no callback URL, already
	/// delivered, given up on, or a payment that never asked.
	/// </summary>
	public int CallbackAttemptsLeft { get; private set; }

	private void QueueCallback() =>
		CallbackAttemptsLeft = CallbackUrl is { Length: > 0 } ? MaxCallbackAttempts : 0;

	/// <summary>
	/// Takes one attempt. Saved before the call goes out, against the row
	/// version: of two deliverers that read the same row only the first to save
	/// has claimed it, and the other must not call.
	/// </summary>
	public bool ClaimCallbackAttempt()
	{
		if (Status != PaymentStatus.Paid || CallbackAttemptsLeft <= 0)
		{
			return false;
		}

		CallbackAttemptsLeft--;
		return true;
	}

	/// <summary>Records that the callback reached its destination, and ends the attempts.</summary>
	public void MarkCallbackNotified(DateTimeOffset now)
	{
		CallbackNotifiedAt = now;
		CallbackAttemptsLeft = 0;
	}
}
