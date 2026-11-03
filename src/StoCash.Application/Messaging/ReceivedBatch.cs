namespace StoCash.Application.Messaging;

/// <summary>
/// What one read of a mailbox returned, and how to record how much of it was
/// handled.
///
/// The read itself moves nothing forward. A mailbox's checkpoint (IMAP's last
/// UID, a Gmail inbox's boundary) advances only through
/// <see cref="AcknowledgeAsync"/>, once the messages have been processed: a
/// stop, a fault or a timeout between reading and processing must leave them
/// to be read again, never skip them. Reprocessing is idempotent; skipping is
/// a payment nobody notices.
/// </summary>
public sealed class ReceivedBatch(
	IReadOnlyList<EmailMessage> messages,
	Func<int, CancellationToken, Task> acknowledge
)
{
	public static ReceivedBatch Empty { get; } = new([], static (_, _) => Task.CompletedTask);

	/// <summary>In the order they must be processed: the oldest first.</summary>
	public IReadOnlyList<EmailMessage> Messages { get; } = messages;

	/// <summary>
	/// Records that the first <paramref name="handled"/> messages, in order,
	/// were processed. The checkpoint moves past those and no further, so
	/// everything after the first one that failed is read again next run.
	/// </summary>
	public Task AcknowledgeAsync(int handled, CancellationToken cancellationToken)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(handled);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(handled, Messages.Count);
		return acknowledge(handled, cancellationToken);
	}
}
