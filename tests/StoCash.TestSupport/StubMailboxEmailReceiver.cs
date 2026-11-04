namespace StoCash.TestSupport;

/// <summary>
/// Stands in for the IMAP mailbox: returns a fixed batch, throws, or never
/// answers — the three things an ingestion run has to cope with — and records
/// how much of the batch the run acknowledged, which is where its checkpoint
/// would have moved.
/// </summary>
public sealed class StubMailboxEmailReceiver : IMailboxEmailReceiver
{
	private readonly IReadOnlyList<EmailMessage> _messages;
	private readonly Exception? _failure;
	private readonly bool _hangsForever;

	public int CallCount { get; private set; }

	/// <summary>How many messages the run acknowledged; null when it never did.</summary>
	public int? Acknowledged { get; private set; }

	private StubMailboxEmailReceiver(
		IReadOnlyList<EmailMessage> messages,
		Exception? failure,
		bool hangsForever
	)
	{
		_messages = messages;
		_failure = failure;
		_hangsForever = hangsForever;
	}

	public static StubMailboxEmailReceiver Returning(params EmailMessage[] messages) =>
		new(messages, null, hangsForever: false);

	public static StubMailboxEmailReceiver ReturningBatch(IReadOnlyList<EmailMessage> messages) =>
		new(messages, null, hangsForever: false);

	public static StubMailboxEmailReceiver Throwing(Exception failure) =>
		new([], failure, hangsForever: false);

	/// <summary>A mailbox that accepts the connection and then never replies.</summary>
	public static StubMailboxEmailReceiver Hanging() => new([], null, hangsForever: true);

	public async Task<ReceivedBatch> ReceiveNewMessagesAsync(
		CycleScope scope,
		CancellationToken cancellationToken = default
	)
	{
		CallCount++;

		if (_failure is not null)
		{
			throw _failure;
		}

		if (_hangsForever)
		{
			await Task.Delay(Timeout.Infinite, cancellationToken);
		}

		return new ReceivedBatch(
			_messages,
			(handled, _) =>
			{
				Acknowledged = handled;
				return Task.CompletedTask;
			}
		);
	}
}
