namespace StoCash.Domain.Payments;

/// <summary>
/// The integrator's webhook as a debt the payment carries, separate from the
/// payment's own state on purpose: whether an integrator's server answered
/// says nothing about whether the money arrived, and conflating the two would
/// make a failed HTTP call look like an unpaid payment.
///
/// One event is owed at a time — the latest thing that happened. A payment
/// flagged for review and confirmed before the first was delivered owes only
/// <see cref="PaymentEventType.Paid"/>: the receiver learns where the payment
/// is, not every step it took. Each event queued gets the next
/// <see cref="CallbackSequence"/>, so its id stays the same across retries
/// and the receiver can tell a retry from news.
///
/// Events come from transitions only: a notification replayed after the fact
/// changes nothing, so it cannot owe an event again.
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
	/// delivered, given up on, or nothing happened yet.
	/// </summary>
	public int CallbackAttemptsLeft { get; private set; }

	/// <summary>The event owed, or last owed.</summary>
	public PaymentEventType? CallbackEvent { get; private set; }

	/// <summary>How many events this payment has queued; the last one's number.</summary>
	public int CallbackSequence { get; private set; }

	/// <summary>When the event owed happened.</summary>
	public DateTimeOffset? CallbackQueuedAt { get; private set; }

	/// <summary>Whether a callback URL is set; without one no event is ever owed.</summary>
	public bool HasCallback => CallbackUrl is { Length: > 0 };

	private void QueueCallback(PaymentEventType type, DateTimeOffset now)
	{
		if (!HasCallback)
		{
			return;
		}

		CallbackEvent = type;
		CallbackSequence++;
		CallbackQueuedAt = now;
		CallbackAttemptsLeft = MaxCallbackAttempts;
	}

	/// <summary>The event owed is no longer true (a review dismissed back to Pending).</summary>
	private void CancelCallback() => CallbackAttemptsLeft = 0;

	/// <summary>
	/// Takes one attempt. Saved before the call goes out, against the row
	/// version: of two deliverers that read the same row only the first to save
	/// has claimed it, and the other must not call.
	/// </summary>
	public bool ClaimCallbackAttempt()
	{
		if (CallbackEvent is null || CallbackAttemptsLeft <= 0)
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
