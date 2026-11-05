using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Application.Validation;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Registering a bank sender on one of the owner's mailboxes.
///
/// A source is as trusted as the mailbox it is on. The probe that proves the
/// forwarding belongs to the mailbox (ConnectedMailboxService.SendProbeAsync),
/// so a source on a proven mailbox is Connected at once, and one on a mailbox
/// still waiting becomes Connected when that mailbox's probe comes back. In
/// SelfHosted mode, or on a direct connection, there is no untrusted hop at all.
///
/// Idempotent per (mailbox, sender): a second account at the same bank shares
/// the source instead of adding a twin matching could not tell apart.
/// </summary>
public sealed class NotificationSourceService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	ConnectedMailboxService mailboxes,
	IOptions<DeploymentOptions> deploymentOptions
)
{
	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<NotificationSource>> TryCreateAsync(
		Guid ownerUserId,
		Guid connectedMailboxId,
		string displayName,
		string senderPattern,
		FilterFormat filterFormat,
		IReadOnlyList<string>? contentKeywords = null,
		string? amountLabel = null,
		string? ibanLabel = null,
		string? debtorLabel = null,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			CreateAsync(
				ownerUserId,
				connectedMailboxId,
				displayName,
				senderPattern,
				filterFormat,
				contentKeywords,
				amountLabel,
				ibanLabel,
				debtorLabel,
				cancellationToken
			)
		);

	public async Task<NotificationSource> CreateAsync(
		Guid ownerUserId,
		Guid connectedMailboxId,
		string displayName,
		string senderPattern,
		FilterFormat filterFormat,
		IReadOnlyList<string>? contentKeywords = null,
		string? amountLabel = null,
		string? ibanLabel = null,
		string? debtorLabel = null,
		CancellationToken cancellationToken = default
	)
	{
		// A source belongs to a mailbox the caller owns: pointing one at
		// someone else's mailbox would route their forwarded mail into this
		// account's reconciliation.
		var mailbox =
			await mailboxes.GetAsync(ownerUserId, connectedMailboxId, cancellationToken)
			?? throw new ArgumentException(
				"No connected mailbox with that id.",
				nameof(connectedMailboxId)
			);

		var pattern = senderPattern?.Trim() ?? string.Empty;
		Task<NotificationSource?> FindAsync(CancellationToken token) =>
			dbContext.NotificationSources.SingleOrDefaultAsync(
				source =>
					source.ConnectedMailboxId == mailbox.Id && source.SenderPattern == pattern,
				token
			);

		var existing = await FindAsync(cancellationToken);
		if (existing is not null)
		{
			return existing;
		}

		var now = timeProvider.GetUtcNow();
		var source = NotificationSource.Create(
			ownerUserId,
			mailbox.Id,
			displayName,
			pattern,
			filterFormat,
			now,
			contentKeywords,
			amountLabel,
			ibanLabel,
			debtorLabel
		);

		if (
			deploymentOptions.Value.Mode == DeploymentMode.SelfHosted
			|| mailbox.Method == MailboxMethod.Direct
			|| mailbox.State == EmailConnectionState.Connected
		)
		{
			source.MarkConnected(now);
		}

		// Two accounts at the same bank turned on at once both pass the check
		// above; the (mailbox, sender) index lets one source through and the
		// other request shares it.
		return await dbContext.AddOrGetExistingAsync(source, FindAsync, cancellationToken);
	}
}
