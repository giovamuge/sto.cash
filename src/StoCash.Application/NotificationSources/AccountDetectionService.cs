using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Application.Validation;
using StoCash.Domain.Notifications;
using StoCash.Domain.Payouts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>What a bank writes from, as the catalog describes it.</summary>
public sealed record DetectionSender(
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string>? ContentKeywords = null,
	string? AmountLabel = null,
	string? IbanLabel = null,
	string? DebtorLabel = null
);

/// <summary>
/// Turning detection on and off for one payout account — the only way the
/// owner meets a notification source.
///
/// The owner thinks in accounts; the mail comes from banks. Turning detection
/// on finds the bank's source on the chosen mailbox, or registers it, and
/// points the account at it. Two accounts at one bank end up on one source,
/// because the bank's notification rarely says which of them the money
/// reached. Turning it off takes the source with it only when no other
/// account still points at it.
/// </summary>
public sealed class AccountDetectionService(
	StoCashDbContext dbContext,
	NotificationSourceService sources,
	MailboxRemovalService removals,
	IOptions<DeploymentOptions> deploymentOptions
)
{
	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<PayoutAccount?>> TryEnableAsync(
		Guid ownerUserId,
		Guid accountId,
		Guid connectedMailboxId,
		DetectionSender sender,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			EnableAsync(ownerUserId, accountId, connectedMailboxId, sender, cancellationToken)
		);

	/// <summary>
	/// Null when the caller owns no account with that id. Throws
	/// ArgumentException when the mailbox is not the caller's.
	/// </summary>
	public async Task<PayoutAccount?> EnableAsync(
		Guid ownerUserId,
		Guid accountId,
		Guid connectedMailboxId,
		DetectionSender sender,
		CancellationToken cancellationToken = default
	)
	{
		ArgumentNullException.ThrowIfNull(sender);

		var account = await FindAsync(ownerUserId, accountId, cancellationToken);
		if (account is null)
		{
			return null;
		}

		var mailbox =
			await dbContext
				.ConnectedMailboxes.AsNoTracking()
				.SingleOrDefaultAsync(
					candidate =>
						candidate.Id == connectedMailboxId && candidate.OwnerUserId == ownerUserId,
					cancellationToken
				)
			?? throw new ArgumentException(
				"No connected mailbox with that id.",
				nameof(connectedMailboxId)
			);

		// SelfHosted owns the ingestion mailbox: the owner's filter, if any,
		// is theirs to write in whatever form they like.
		var format =
			deploymentOptions.Value.Mode == DeploymentMode.SelfHosted
				? FilterFormat.Manual
				: mailbox.Provider;

		var source = await sources.CreateAsync(
			ownerUserId,
			mailbox.Id,
			sender.DisplayName,
			sender.SenderPattern,
			format,
			sender.ContentKeywords,
			sender.AmountLabel,
			sender.IbanLabel,
			sender.DebtorLabel,
			cancellationToken
		);

		var previous = account.NotificationSourceId;
		account.WatchWith(source.Id);
		await dbContext.SaveChangesAsync(cancellationToken);

		if (previous is { } old && old != source.Id)
		{
			await removals.RemoveSourceIfUnwatchedAsync(ownerUserId, old, cancellationToken);
		}

		return account;
	}

	/// <summary>False when the caller owns no account with that id.</summary>
	public async Task<bool> DisableAsync(
		Guid ownerUserId,
		Guid accountId,
		CancellationToken cancellationToken = default
	)
	{
		var account = await FindAsync(ownerUserId, accountId, cancellationToken);
		if (account is null)
		{
			return false;
		}

		var previous = account.NotificationSourceId;
		account.WatchWith(null);
		await dbContext.SaveChangesAsync(cancellationToken);

		if (previous is { } old)
		{
			await removals.RemoveSourceIfUnwatchedAsync(ownerUserId, old, cancellationToken);
		}

		return true;
	}

	private Task<PayoutAccount?> FindAsync(
		Guid ownerUserId,
		Guid accountId,
		CancellationToken cancellationToken
	) =>
		dbContext.PayoutAccounts.SingleOrDefaultAsync(
			account => account.Id == accountId && account.OwnerUserId == ownerUserId,
			cancellationToken
		);
}
