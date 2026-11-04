using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Webhooks;
using StoCash.Email.Configuration;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Email.Ingestion;

/// <summary>
/// One complete ingestion pass: fetch whatever the mailbox has that has not
/// been processed yet, and run each message through
/// <see cref="EmailIngestionPipeline"/>.
///
/// This type knows nothing about *when* it runs. Scheduling belongs to the
/// operating system (a systemd timer invoking the worker), not to the
/// application — so there is no timer, no delay loop and no long-lived host
/// here. The same call is what a future push endpoint (Gmail → Pub/Sub →
/// StoCash) would make, with the receiver replaced by the pushed message.
///
/// Failures propagate. A one-shot process must be able to exit non-zero when
/// the job did not do its job; swallowing the exception here would make a
/// broken mailbox look like a successful run in `journalctl`.
/// </summary>
public sealed partial class EmailIngestionRunner(
	IMailboxEmailReceiver receiver,
	IDirectMailboxReceiver directReceiver,
	NotificationSourceResolver sourceResolver,
	EmailIngestionPipeline pipeline,
	MailboxInbox inbox,
	PaymentCallbackDelivery callbacks,
	StoCashDbContext dbContext,
	IOptions<ImapReceiverOptions> options,
	ILogger<EmailIngestionRunner> logger
)
{
	public async Task<EmailIngestionOutcome> RunOnceAsync(
		CancellationToken cancellationToken = default
	)
	{
		// Once a run, up front: the inbox's retention holds whether or not
		// there is mail, and a run that breaks halfway has still kept it.
		await inbox.PurgeExpiredAsync(cancellationToken);

		var outcome = await ReadAndProcessAsync(cancellationToken);

		// After the batch, never inside it: a slow integrator holds up the end
		// of the run, not the mail. This is also where a callback that failed
		// before is tried again.
		await callbacks.DeliverPendingAsync(cancellationToken);
		return outcome;
	}

	private async Task<EmailIngestionOutcome> ReadAndProcessAsync(
		CancellationToken cancellationToken
	)
	{
		var settings = options.Value;
		var batches = new List<ReceivedBatch>(2);
		var timedOut = false;
		var cycle = new CycleScope(sourceResolver);

		if (settings.Enabled)
		{
			var operational = await ReceiveWithTimeoutAsync(
				token => receiver.ReceiveNewMessagesAsync(cycle, token),
				settings.CycleTimeout,
				cancellationToken
			);
			if (operational is null)
			{
				timedOut = true;
			}
			else
			{
				batches.Add(operational);
			}
		}

		// Inboxes connected directly are read whether or not the operational
		// mailbox is configured — someone using StoCash only with their own
		// Gmail has none — and whether or not it answered: each is bounded on
		// its own clock by the receiver.
		var direct = await directReceiver.ReceiveAsync(cancellationToken);
		batches.Add(direct);

		if (!settings.Enabled && direct.Messages.Count == 0)
		{
			logger.LogInformation(
				"Operational mailbox disabled (Email:Imap:Enabled=false) and no direct mail; nothing to do"
			);
			return EmailIngestionOutcome.Disabled();
		}

		var received = batches.Sum(batch => batch.Messages.Count);
		logger.LogInformation("Received {MessageCount} new message(s)", received);

		NotificationSourceScope? scope = null;
		var processed = 0;
		foreach (var batch in batches)
		{
			if (batch.Messages.Count == 0)
			{
				// The mail the server filtered out is past too.
				await batch.AcknowledgeAsync(0, CancellationToken.None);
				continue;
			}

			scope ??= await cycle.GetAsync(cancellationToken);
			processed += await ProcessAsync(batch, scope, cancellationToken);
		}

		return timedOut
			? EmailIngestionOutcome.TimedOut(received, processed)
			: EmailIngestionOutcome.Completed(received, processed);
	}
}
