using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// In Cloud mode a new source starts Pending and stays there until an OTP
/// probe round-trips through the customer's forwarding filter. The probe is
/// <em>not</em> sent here: at creation time the user has not been shown the
/// filter yet, let alone imported it, so a probe sent now is never forwarded
/// and verification hangs for ever. Sending it is an explicit step the user
/// takes once the filter is installed — see
/// <c>NotificationSourceService.Verification.cs</c>.
///
/// In SelfHosted mode there is no untrusted hop at all — the operator's own
/// IMAP credentials already prove mailbox access — so the source is connected
/// immediately and no probe is ever involved.
/// </summary>
public sealed partial class NotificationSourceService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	VerificationProbeSender probeSender,
	ConnectedMailboxService mailboxes,
	IOptions<DeploymentOptions> deploymentOptions
)
{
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
		Guid? payoutAccountId = null,
		CancellationToken cancellationToken = default
	)
	{
		// A source belongs to a mailbox the caller owns, or to none: pointing
		// one at someone else's mailbox would route their forwarded mail into
		// this account's reconciliation.
		var mailbox =
			await mailboxes.GetAsync(ownerUserId, connectedMailboxId, cancellationToken)
			?? throw new ArgumentException(
				"No connected mailbox with that id.",
				nameof(connectedMailboxId)
			);

		var code = await GenerateUniqueCodeAsync(cancellationToken);
		var now = timeProvider.GetUtcNow();

		// A link to an account the caller does not own would let one customer
		// annotate another's account, so an unowned id is dropped rather than
		// stored — the source itself is still perfectly usable without it.
		var linkedAccountId = await ResolveOwnedAccountAsync(
			ownerUserId,
			payoutAccountId,
			cancellationToken
		);

		var source = NotificationSource.Create(
			ownerUserId,
			mailbox.Id,
			displayName,
			senderPattern,
			filterFormat,
			code,
			now,
			contentKeywords,
			amountLabel,
			ibanLabel,
			debtorLabel,
			linkedAccountId
		);

		// No untrusted hop to prove: SelfHosted owns the ingestion mailbox, and
		// a direct connection reads the owner's own inbox with the login that
		// created it. A mailbox whose probe already came back has proven its
		// forwarding and the marker every filter for it carries; another probe
		// would prove nothing more, and the bank's own sender half is shown by
		// FirstNotificationAt instead.
		if (
			deploymentOptions.Value.Mode == DeploymentMode.SelfHosted
			|| mailbox.Method == MailboxMethod.Direct
			|| mailbox.State == EmailConnectionState.Connected
		)
		{
			source.TryVerify(code, now);
		}

		dbContext.NotificationSources.Add(source);
		await dbContext.SaveChangesAsync(cancellationToken);

		return source;
	}

	private async Task<Guid?> ResolveOwnedAccountAsync(
		Guid ownerUserId,
		Guid? payoutAccountId,
		CancellationToken cancellationToken
	)
	{
		if (payoutAccountId is not { } id || id == Guid.Empty)
		{
			return null;
		}

		var owned = await dbContext.PayoutAccounts.AnyAsync(
			account => account.Id == id && account.OwnerUserId == ownerUserId,
			cancellationToken
		);

		return owned ? id : null;
	}
}
