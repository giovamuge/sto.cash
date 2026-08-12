namespace StoCash.Email.Ingestion;

/// <summary>
/// How a single ingestion run ended. Returned rather than thrown for the
/// expected outcomes, so the caller — a one-shot worker process today, a
/// push endpoint later — decides what they mean in its own context.
/// </summary>
public enum EmailIngestionStatus
{
	/// <summary>The run completed; see the message counts for what it did.</summary>
	Completed,

	/// <summary>Email:Imap:Enabled is false, so there was nothing to do.</summary>
	Disabled,

	/// <summary>
	/// The mailbox did not answer within CycleTimeout. Nothing was consumed:
	/// the checkpoint only moves once a message has actually been handled, so
	/// the next run picks up exactly where this one stopped.
	/// </summary>
	TimedOut,
}

/// <summary>Result of one ingestion run.</summary>
public readonly record struct EmailIngestionOutcome(
	EmailIngestionStatus Status,
	int MessagesReceived,
	int MessagesProcessed
)
{
	public static EmailIngestionOutcome Disabled() => new(EmailIngestionStatus.Disabled, 0, 0);

	public static EmailIngestionOutcome TimedOut() => new(EmailIngestionStatus.TimedOut, 0, 0);

	public static EmailIngestionOutcome Completed(int received, int processed) =>
		new(EmailIngestionStatus.Completed, received, processed);
}
