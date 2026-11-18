using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Email.DependencyInjection;
using StoCash.Email.Ingestion;

namespace StoCash.Email.Receiving;

/// <summary>
/// Development only: the owner's forwarding filter, played locally. A probe
/// addressed to a forwarding mailbox is handed to the ingestion pipeline on
/// that mailbox's ingest address — what Gmail → Email Routing → tunnel →
/// /inbound/email would deliver — so onboarding can be completed without the
/// tunnel. It runs the real pipeline, attribution included, not a shortcut
/// that marks the mailbox verified.
///
/// Only the probe: it is the one message the owner's filter is built to let
/// through. Everything else (verification links, password resets, notices)
/// goes out through the configured service as usual.
/// </summary>
public sealed class ProbeLoopbackEmailSender(
	[FromKeyedServices(EmailServiceCollectionExtensions.DeliveryKey)] IEmailSender delivery,
	MailboxQueries mailboxes,
	IngestAddressFactory addresses,
	NotificationSourceResolver sources,
	EmailIngestionPipeline pipeline,
	TimeProvider timeProvider,
	ILogger<ProbeLoopbackEmailSender> logger
) : IEmailSender
{
	private const string LoopbackFrom = "loopback@localhost";

	public async Task SendAsync(
		OutgoingEmailMessage message,
		CancellationToken cancellationToken = default
	)
	{
		var localParts = message.Subject.Contains(
			FilterMarker.VerifyMarker,
			StringComparison.Ordinal
		)
			? await mailboxes.FindForwardingLocalPartsAsync(message.To, cancellationToken)
			: [];

		if (localParts.Count == 0)
		{
			await delivery.SendAsync(message, cancellationToken);
			return;
		}

		foreach (var localPart in localParts)
		{
			var ingestAddress = $"{localPart}@{addresses.Domain}";
			var scope = await sources.LoadScopeForAsync(ingestAddress, cancellationToken);
			var result = await pipeline.ProcessAsync(
				new EmailMessage(
					LoopbackFrom,
					message.Subject,
					message.Body,
					timeProvider.GetUtcNow(),
					ingestAddress
				),
				scope,
				cancellationToken
			);

			logger.LogInformation(
				"Development loopback: the probe to {Recipient} was delivered to {IngestAddress} "
					+ "as if forwarded ({Outcome})",
				message.To,
				ingestAddress,
				result.Outcome
			);
		}
	}
}
