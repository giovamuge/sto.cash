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
	}

	[Fact]
	public async Task WhenTheMailboxNeverAnswers_ReportsTimedOut_RatherThanHanging()
	{
		var runner = CreateRunner(
			StubMailboxEmailReceiver.Hanging(),
			cycleTimeout: TimeSpan.FromMilliseconds(150)
		);

		var outcome = await runner.RunOnceAsync();

		Assert.Equal(EmailIngestionStatus.TimedOut, outcome.Status);
		Assert.Equal(0, outcome.MessagesProcessed);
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
		TimeSpan? cycleTimeout = null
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
			new NoDirectMailboxes(),
			sourceResolver,
			pipeline,
			imapOptions,
			NullLogger<EmailIngestionRunner>.Instance
		);
	}

	public void Dispose() => _database.Dispose();
}

/// <summary>No customer has connected an inbox directly.</summary>
file sealed class NoDirectMailboxes : IDirectMailboxReceiver
{
	public Task<IReadOnlyList<EmailMessage>> ReceiveAsync(
		CancellationToken cancellationToken = default
	) => Task.FromResult<IReadOnlyList<EmailMessage>>([]);
}
