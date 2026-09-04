using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// In Cloud mode, a new source starts Pending and an OTP probe is sent to
/// prove the customer's forwarding filter actually reaches StoCash's mailbox
/// before it is trusted. In SelfHosted mode there is no such untrusted hop —
/// the operator's own IMAP credentials already prove mailbox access — so the
/// source is connected immediately and no probe is sent.
///
/// Re-proving a source that has already been created lives in
/// <c>NotificationSourceService.Verification.cs</c>.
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

		var selfHosted = deploymentOptions.Value.Mode == DeploymentMode.SelfHosted;
		if (selfHosted)
		{
			source.TryVerify(code, now);
		}

		dbContext.NotificationSources.Add(source);
		await dbContext.SaveChangesAsync(cancellationToken);

		if (!selfHosted)
		{
			await probeSender.SendAsync(mailbox.Address, code, cancellationToken);
		}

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
