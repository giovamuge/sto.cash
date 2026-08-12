using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Ingestion;

/// <summary>
/// What happens to one ingested message, independent of how it arrived:
/// verification probes are absorbed first, then the message is attributed to a
/// configured source, parsed, and reconciled.
///
/// Kept separate from the hosted service so the polling schedule and the
/// per-message decisions can be read — and changed — independently.
/// </summary>
public sealed class EmailIngestionPipeline(
	IEmailParser parser,
	ReconciliationService reconciliationService,
	NotificationSourceVerificationService verificationService,
	NotificationSourceResolver sourceResolver,
	ILogger<EmailIngestionPipeline> logger
)
{
	public async Task ProcessAsync(
		EmailMessage message,
		IReadOnlyList<NotificationSource> sources,
		CancellationToken cancellationToken
	)
	{
		if (await verificationService.TryHandleAsync(message, cancellationToken))
		{
			return;
		}

		var matched = NotificationSourceResolver.Match(sources, message.From);
		var match = await sourceResolver.WithTemplatesAsync(matched, cancellationToken);

		var notification = parser.Parse(message, match.Source, match.Templates);
		if (notification is null)
		{
			logger.LogWarning(
				"Could not extract a payment notification from a message received at {ReceivedAt}",
				message.ReceivedAt
			);
			return;
		}

		// The matched source is what attributes a message to a customer: the
		// ingestion mailbox is shared, so without it a tokenless notification
		// cannot be tied to anyone, and reconciliation will refuse to guess.
		var result = await reconciliationService.ReconcileAsync(
			notification,
			match.Source?.OwnerUserId,
			cancellationToken
		);
		logger.LogInformation(
			"Reconciled notification for token {Token}: {Outcome}",
			notification.Token,
			result.Outcome
		);
	}
}
