using Microsoft.EntityFrameworkCore;
using StoCash.Application.Banking;
using StoCash.Application.Mailboxes;
using StoCash.Domain.Mailboxes;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Deletes an account and everything it owns — required of any app that lets
/// people create an account (Apple HIG, "Deleting accounts"; App Review), and
/// the only honest reading of "delete": nothing is kept, deactivated or
/// anonymised.
///
/// Gmail grants are revoked at Google, and bank sessions closed at the bank,
/// first, so the account stops being able
/// to read anyone's mail before its record disappears. The rest is one
/// transaction over the domain data, children before parents, then the user
/// row, whose sessions, API keys and external logins cascade with it.
/// Re-running after a failure finishes the job: every step is "delete what is
/// still there".
/// </summary>
public sealed class AccountDeletionService(
	StoCashDbContext db,
	GmailConnectionService gmail,
	BankConnectionService banks,
	UserStore users
)
{
	public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
	{
		var directMailboxes = await db
			.ConnectedMailboxes.Where(mailbox =>
				mailbox.OwnerUserId == userId && mailbox.Method == MailboxMethod.Direct
			)
			.Select(mailbox => mailbox.Id)
			.ToListAsync(cancellationToken);
		foreach (var mailboxId in directMailboxes)
		{
			await gmail.DisconnectAsync(userId, mailboxId, cancellationToken);
		}

		foreach (var connection in await banks.ListAsync(userId, cancellationToken))
		{
			await banks.DisconnectAsync(userId, connection.Id, cancellationToken);
		}

		await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
		{
			await DeleteOwnedAsync(userId, cancellationToken);
			await transaction.CommitAsync(cancellationToken);
		}

		return await users.DeleteAsync(userId, cancellationToken);
	}

	private async Task DeleteOwnedAsync(Guid userId, CancellationToken cancellationToken)
	{
		var payments = db.AllPayments().Where(payment => payment.OwnerUserId == userId);
		var sources = db.NotificationSources.Where(source => source.OwnerUserId == userId);

		await db
			.PaymentLinkEvents.Where(entry =>
				payments.Any(payment => payment.Id == entry.PaymentId)
			)
			.ExecuteDeleteAsync(cancellationToken);
		await db
			.PaymentNotices.Where(notice => payments.Any(payment => payment.Id == notice.PaymentId))
			.ExecuteDeleteAsync(cancellationToken);
		await payments.ExecuteDeleteAsync(cancellationToken);
		await db
			.PaymentSchedules.Where(schedule => schedule.OwnerUserId == userId)
			.ExecuteDeleteAsync(cancellationToken);

		await db.DeleteWithTemplatesAsync(sources, cancellationToken);

		var mailboxes = db.ConnectedMailboxes.Where(mailbox => mailbox.OwnerUserId == userId);
		await db
			.InboxEntries.Where(entry => entry.OwnerUserId == userId)
			.ExecuteDeleteAsync(cancellationToken);
		await db
			.MailboxCredentials.Where(credential =>
				mailboxes.Any(mailbox => mailbox.Id == credential.MailboxId)
			)
			.ExecuteDeleteAsync(cancellationToken);
		await mailboxes.ExecuteDeleteAsync(cancellationToken);

		await db
			.BankConnections.Where(connection => connection.OwnerUserId == userId)
			.ExecuteDeleteAsync(cancellationToken);
		await db
			.BankAuthorizations.Where(authorization => authorization.OwnerUserId == userId)
			.ExecuteDeleteAsync(cancellationToken);

		await db
			.PayoutAccounts.Where(account => account.OwnerUserId == userId)
			.ExecuteDeleteAsync(cancellationToken);
		await db
			.PayeeProfiles.Where(profile => profile.OwnerUserId == userId)
			.ExecuteDeleteAsync(cancellationToken);
		await db
			.Subscriptions.Where(subscription => subscription.OwnerUserId == userId)
			.ExecuteDeleteAsync(cancellationToken);
	}
}
