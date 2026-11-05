using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Mailboxes;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>Reads about a mailbox that the console and the dev tools ask for.</summary>
public sealed class MailboxQueries(StoCashDbContext dbContext)
{
	/// <summary>
	/// The Gmail grant behind a direct mailbox of the owner, or null for a
	/// forwarding one (or someone else's). The token is ciphertext either way.
	/// </summary>
	public async Task<MailboxCredential?> GetDirectCredentialAsync(
		Guid ownerUserId,
		Guid mailboxId,
		CancellationToken cancellationToken = default
	)
	{
		var owned = await dbContext
			.ConnectedMailboxes.AsNoTracking()
			.AnyAsync(
				mailbox => mailbox.Id == mailboxId && mailbox.OwnerUserId == ownerUserId,
				cancellationToken
			);

		return owned
			? await dbContext
				.MailboxCredentials.AsNoTracking()
				.SingleOrDefaultAsync(entry => entry.MailboxId == mailboxId, cancellationToken)
			: null;
	}

	/// <summary>Development only: the probe code, so a script can finish onboarding.</summary>
	public async Task<string?> FindVerificationCodeAsync(
		Guid mailboxId,
		CancellationToken cancellationToken = default
	) =>
		await dbContext
			.ConnectedMailboxes.AsNoTracking()
			.Where(mailbox => mailbox.Id == mailboxId)
			.Select(mailbox => mailbox.VerificationCode)
			.SingleOrDefaultAsync(cancellationToken);
}
