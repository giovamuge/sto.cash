using Microsoft.EntityFrameworkCore;
using StoCash.Application.Abstractions;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

// Taking a connection down, and storing a new one.
public sealed partial class GmailConnectionService
{
	/// <summary>Revokes the grant at Google and deletes it. False when the mailbox is not the caller's.</summary>
	public async Task<bool> DisconnectAsync(
		Guid ownerUserId,
		Guid mailboxId,
		CancellationToken cancellationToken = default
	)
	{
		var mailbox = await mailboxes.GetAsync(ownerUserId, mailboxId, cancellationToken);
		if (mailbox is null)
		{
			return false;
		}

		var credential = await dbContext.MailboxCredentials.SingleOrDefaultAsync(
			entry => entry.MailboxId == mailboxId,
			cancellationToken
		);
		if (credential is not null)
		{
			if (protector.IsConfigured)
			{
				await google.RevokeAsync(
					protector.Unprotect(credential.ProtectedRefreshToken),
					cancellationToken
				);
			}
			dbContext.MailboxCredentials.Remove(credential);
		}

		mailbox.DisconnectDirect();
		await dbContext.SaveChangesAsync(cancellationToken);
		return true;
	}

	private async Task<ConnectedMailbox> ConnectAsync(
		Guid owner,
		GmailGrant grant,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		var mailbox = await mailboxes.CreateAsync(
			owner,
			grant.AccountEmail,
			FilterFormat.Gmail,
			cancellationToken
		);
		mailbox.ConnectDirect(now);

		await dbContext
			.MailboxCredentials.Where(entry => entry.MailboxId == mailbox.Id)
			.ExecuteDeleteAsync(cancellationToken);

		dbContext.MailboxCredentials.Add(
			MailboxCredential.Create(
				mailbox.Id,
				grant.AccountEmail,
				protector.Protect(grant.RefreshToken),
				now
			)
		);
		await dbContext.SaveChangesAsync(cancellationToken);
		return mailbox;
	}
}
