using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Email.Configuration;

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
public sealed class EmailIngestionRunner(
	IMailboxEmailReceiver receiver,
	NotificationSourceResolver sourceResolver,
	EmailIngestionPipeline pipeline,
	IOptions<ImapReceiverOptions> options,
	ILogger<EmailIngestionRunner> logger
)
{
	public async Task<EmailIngestionOutcome> RunOnceAsync(
		CancellationToken cancellationToken = default
	)
	{
		var settings = options.Value;

		if (!settings.Enabled)
		{
			logger.LogInformation(
				"Email ingestion is disabled (Email:Imap:Enabled=false); nothing to do"
			);
			return EmailIngestionOutcome.Disabled();
		}

		var messages = await ReceiveWithTimeoutAsync(settings.CycleTimeout, cancellationToken);
		if (messages is null)
		{
			return EmailIngestionOutcome.TimedOut();
		}

		logger.LogInformation("Received {MessageCount} new message(s)", messages.Count);

		if (messages.Count == 0)
		{
			return EmailIngestionOutcome.Completed(0, 0);
		}

		var sources = await sourceResolver.LoadSourcesAsync(cancellationToken);

		var processed = 0;
		foreach (var message in messages)
		{
			await pipeline.ProcessAsync(message, sources, cancellationToken);
			processed++;
		}

		return EmailIngestionOutcome.Completed(messages.Count, processed);
	}

	/// <summary>
	/// Returns null when the mailbox did not answer in time. The timeout
	/// guards against a stalled IMAP connection holding the process open
	/// indefinitely — with a periodic scheduler that would eventually pile up
	/// runs that never finish.
	/// </summary>
	private async Task<IReadOnlyList<EmailMessage>?> ReceiveWithTimeoutAsync(
		TimeSpan cycleTimeout,
		CancellationToken cancellationToken
	)
	{
		using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(
			cancellationToken
		);
		timeoutSource.CancelAfter(cycleTimeout);

		try
		{
			return await receiver.ReceiveNewMessagesAsync(timeoutSource.Token);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			logger.LogError(
				"Mailbox did not respond within {CycleTimeout}; no message was consumed and the "
					+ "next run will resume from the same checkpoint",
				cycleTimeout
			);
			return null;
		}
	}
}
