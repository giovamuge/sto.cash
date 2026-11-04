using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Mailboxes;
using StoCash.Application.Reconciliation;
using StoCash.Application.Webhooks;
using StoCash.Email.Ingestion;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Email.Tests;

/// <summary>
/// The ingestion runner wired as the worker wires it, over a throwaway
/// database and a fake clock, for the tests about what a run does.
/// </summary>
internal sealed class IngestionRunnerFixture : IDisposable
{
	private readonly SqliteTestDatabase _database = new();

	internal FakeTimeProvider Time { get; } =
		new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

	internal StoCashDbContext Context => _database.Context;

	internal TestCallbackNotifier Callbacks { get; }

	private readonly DeploymentMode _mode;

	internal IngestionRunnerFixture(
		TestCallbackNotifier? callbacks = null,
		DeploymentMode mode = DeploymentMode.Cloud
	)
	{
		Callbacks = callbacks ?? new TestCallbackNotifier();
		_mode = mode;
	}

	internal PaymentCallbackDelivery Delivery =>
		new(Context, Callbacks.Notifier, Time, NullLogger<PaymentCallbackDelivery>.Instance);

	internal MailboxInbox Inbox() => new(Context, Time, TestOptions.Ingest());

	internal EmailIngestionRunner CreateRunner(
		IMailboxEmailReceiver receiver,
		bool enabled = true,
		TimeSpan? cycleTimeout = null,
		IDirectMailboxReceiver? direct = null
	)
	{
		var paymentOptions = Options.Create(new PaymentOptions());
		var sourceResolver = new NotificationSourceResolver(
			Context,
			TestMailboxes.Addresses,
			TestOptions.Deployment(_mode)
		);

		var pipeline = new EmailIngestionPipeline(
			new DeterministicEmailParser(),
			new ReconciliationService(
				Context,
				new PaymentCandidateResolver(Context, paymentOptions),
				TestOptions.Reconciliation(),
				TestOptions.Deployment(_mode)
			),
			new NotificationSourceVerificationService(
				Context,
				Time,
				NullLogger<NotificationSourceVerificationService>.Instance
			),
			new ForwardingConfirmationService(
				Context,
				Time,
				NullLogger<ForwardingConfirmationService>.Instance
			),
			Inbox(),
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
			direct ?? new NoDirectMailboxes(),
			sourceResolver,
			pipeline,
			Inbox(),
			Delivery,
			Context,
			imapOptions,
			NullLogger<EmailIngestionRunner>.Instance
		);
	}

	public void Dispose() => _database.Dispose();

	private sealed class NoDirectMailboxes : IDirectMailboxReceiver
	{
		public Task<ReceivedBatch> ReceiveAsync(CancellationToken cancellationToken = default) =>
			Task.FromResult(ReceivedBatch.Empty);
	}
}
