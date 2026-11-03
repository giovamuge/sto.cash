using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// The runner is the whole job, independent of what triggered it. These cover
/// the outcomes the worker turns into exit codes, and — most importantly —
/// that a run which cannot reach the mailbox consumes nothing, so the next
/// scheduled run repeats exactly the same work.
/// </summary>
public class EmailIngestionRunnerTests : IDisposable
{
	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);

	[Fact]
	public async Task WhenImapIsDisabled_ReportsDisabled_AndNeverTouchesTheMailbox()
	{
		var receiver = StubMailboxEmailReceiver.Returning();
		var runner = CreateRunner(receiver, enabled: false);

		var outcome = await runner.RunOnceAsync();

		Assert.Equal(EmailIngestionStatus.Disabled, outcome.Status);
		Assert.Equal(0, receiver.CallCount);
	}

	[Fact]
	public async Task WithNoNewMail_CompletesWithoutProcessingAnything()
	{
		var runner = CreateRunner(StubMailboxEmailReceiver.Returning());

		var outcome = await runner.RunOnceAsync();

		Assert.Equal(EmailIngestionStatus.Completed, outcome.Status);
		Assert.Equal(0, outcome.MessagesReceived);
		Assert.Equal(0, outcome.MessagesProcessed);
	}

	[Fact]
	public async Task AnEmptyBatchIsStillAcknowledged_SoFilteredMailIsPast()
	{
		var receiver = StubMailboxEmailReceiver.Returning();
		var runner = CreateRunner(receiver);

		await runner.RunOnceAsync();

		Assert.Equal(0, receiver.Acknowledged);
	}

	[Fact]
	public async Task ProcessesEveryReceivedMessage()
	{
		var receiver = StubMailboxEmailReceiver.Returning(
			Message("Token: PAYX7K29Q4M"),
			Message("Nothing useful here")
		);
		var runner = CreateRunner(receiver);

		var outcome = await runner.RunOnceAsync();

		Assert.Equal(EmailIngestionStatus.Completed, outcome.Status);
		Assert.Equal(2, outcome.MessagesReceived);
		Assert.Equal(2, outcome.MessagesProcessed);
		Assert.Equal(2, receiver.Acknowledged);
	}

	[Fact]
	public async Task WhenProcessingFailsMidBatch_OnlyTheHandledMessagesAreAcknowledged()
	{
		// The run broke on the second message: the first is past, the second
		// and third must be read again next run, and the failure still
		// reaches the worker's exit code.
		var receiver = StubMailboxEmailReceiver.ReturningBatch(
			new FailsAt(
				index: 1,
				Message("Token: PAYX7K29Q4M"),
				Message("Second"),
				Message("Third")
			)
		);
		var runner = CreateRunner(receiver);

		await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunOnceAsync());

		Assert.Equal(1, receiver.Acknowledged);
	}

	[Fact]
	public async Task WhenTheMailboxNeverAnswers_DirectMailIsStillProcessed()
	{
		var runner = CreateRunner(
			StubMailboxEmailReceiver.Hanging(),
			cycleTimeout: TimeSpan.FromMilliseconds(150),
			direct: new DirectMailboxes(Message("Token: PAYX7K29Q4M"))
		);

		var outcome = await runner.RunOnceAsync();

		Assert.Equal(EmailIngestionStatus.TimedOut, outcome.Status);
		Assert.Equal(1, outcome.MessagesProcessed);
	}

	[Fact]
	public async Task WhenTheMailboxNeverAnswers_ReportsTimedOut_RatherThanHanging()
	{
		var receiver = StubMailboxEmailReceiver.Hanging();
		var runner = CreateRunner(receiver, cycleTimeout: TimeSpan.FromMilliseconds(150));

		var outcome = await runner.RunOnceAsync();

		Assert.Equal(EmailIngestionStatus.TimedOut, outcome.Status);
		Assert.Equal(0, outcome.MessagesProcessed);
		Assert.Null(receiver.Acknowledged);
	}

	[Fact]
	public async Task WhenTheMailboxFails_TheExceptionPropagates()
	{
		// A one-shot process must be able to exit non-zero: swallowing this
		// would make a broken mailbox look like a successful run.
		var runner = CreateRunner(
			StubMailboxEmailReceiver.Throwing(new InvalidOperationException("IMAP exploded"))
		);

		await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunOnceAsync());
	}

	private static EmailMessage Message(string body) =>
		new("notifications@testbank.example", "Payment received", body, DateTimeOffset.UnixEpoch);

	private EmailIngestionRunner CreateRunner(
		StubMailboxEmailReceiver receiver,
		bool enabled = true,
		TimeSpan? cycleTimeout = null,
		IDirectMailboxReceiver? direct = null
	)
	{
		var context = _database.Context;
		var paymentOptions = Options.Create(new PaymentOptions());
		var sourceResolver = new NotificationSourceResolver(
			context,
			TestMailboxes.Addresses,
			TestOptions.Deployment()
		);

		var pipeline = new EmailIngestionPipeline(
			new DeterministicEmailParser(),
			new ReconciliationService(
				context,
				new PaymentCandidateResolver(context, paymentOptions),
				TestCallbackNotifier.Unused(),
				_timeProvider,
				TestOptions.Reconciliation(),
				TestOptions.Deployment()
			),
			new NotificationSourceVerificationService(
				context,
				_timeProvider,
				NullLogger<NotificationSourceVerificationService>.Instance
			),
			new ForwardingConfirmationService(
				context,
				_timeProvider,
				NullLogger<ForwardingConfirmationService>.Instance
			),
			sourceResolver,
			new MailboxInbox(context, _timeProvider, TestOptions.Ingest()),
			NullLogger<EmailIngestionPipeline>.Instance
		);

		var imapOptions = Options.Create(
			new ImapReceiverOptions
			{
				Enabled = enabled,
				CycleTimeout = cycleTimeout ?? TimeSpan.FromMinutes(2),
			}
		);

		return new EmailIngestionRunner(
			receiver,
			direct ?? new DirectMailboxes(),
			sourceResolver,
			pipeline,
			imapOptions,
			NullLogger<EmailIngestionRunner>.Instance
		);
	}

	public void Dispose() => _database.Dispose();
}

/// <summary>The inboxes customers connected directly; none by default.</summary>
file sealed class DirectMailboxes(params EmailMessage[] messages) : IDirectMailboxReceiver
{
	public Task<ReceivedBatch> ReceiveAsync(CancellationToken cancellationToken = default) =>
		Task.FromResult(new ReceivedBatch(messages, (_, _) => Task.CompletedTask));
}

/// <summary>A batch whose processing breaks as it reaches one message.</summary>
file sealed class FailsAt(int index, params EmailMessage[] messages) : IReadOnlyList<EmailMessage>
{
	public EmailMessage this[int position] => messages[position];

	public int Count => messages.Length;

	public IEnumerator<EmailMessage> GetEnumerator()
	{
		for (var position = 0; position < messages.Length; position++)
		{
			if (position == index)
			{
				throw new InvalidOperationException("processing broke");
			}
			yield return messages[position];
		}
	}

	System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() =>
		GetEnumerator();
}
