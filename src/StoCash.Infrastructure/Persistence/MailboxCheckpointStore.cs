using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Mailboxes;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Persistence for "how far have we read this folder?". It lives with the
/// rest of the storage rather than in the Email layer, so the IMAP receiver
/// reads as a sequence of decisions rather than a mix of protocol and storage.
///
/// Updates use ExecuteUpdateAsync (a direct bulk UPDATE) keyed on Folder
/// (unique, string) rather than tracking the entity or keying on Id (Guid):
/// both SaveChangesAsync's RETURNING-based affected-row check and a plain
/// ExecuteUpdateAsync keyed on Id consistently failed to match this table's
/// own row via a parameterized Guid comparison in this environment —
/// SaveChangesAsync threw DbUpdateConcurrencyException, ExecuteUpdateAsync
/// silently updated 0 rows — even though the row demonstrably existed and an
/// identical Folder-keyed query matched it fine. Keying on Folder sidesteps
/// whatever that Guid-comparison issue is.
/// </summary>
public sealed class MailboxCheckpointStore(StoCashDbContext dbContext, TimeProvider timeProvider)
{
	public Task<MailboxCheckpoint?> FindAsync(string folder, CancellationToken cancellationToken) =>
		dbContext.MailboxCheckpoints.SingleOrDefaultAsync(
			checkpoint => checkpoint.Folder == folder,
			cancellationToken
		);

	/// <summary>
	/// First time this folder is seen: start watching from its current tip
	/// rather than backfilling every pre-existing message — connecting an
	/// established mailbox should start from "now", not replay its history.
	/// </summary>
	public async Task CreateAsync(
		string folder,
		uint uidValidity,
		uint tipUid,
		CancellationToken cancellationToken
	)
	{
		var checkpoint = MailboxCheckpoint.Create(
			folder,
			uidValidity,
			tipUid,
			timeProvider.GetUtcNow()
		);

		dbContext.MailboxCheckpoints.Add(checkpoint);
		await dbContext.SaveChangesAsync(cancellationToken);
	}

	/// <summary>
	/// The server reassigned UIDs (UidValidity changed): old UIDs are no
	/// longer comparable, so restart from a fresh baseline.
	/// </summary>
	public Task ResetAsync(
		string folder,
		uint uidValidity,
		uint tipUid,
		CancellationToken cancellationToken
	)
	{
		var now = timeProvider.GetUtcNow();

		return dbContext
			.MailboxCheckpoints.Where(checkpoint => checkpoint.Folder == folder)
			.ExecuteUpdateAsync(
				setters =>
					setters
						.SetProperty(checkpoint => checkpoint.UidValidity, uidValidity)
						.SetProperty(checkpoint => checkpoint.LastProcessedUid, tipUid)
						.SetProperty(checkpoint => checkpoint.UpdatedAt, now),
				cancellationToken
			);
	}

	public Task AdvanceAsync(string folder, uint uid, CancellationToken cancellationToken)
	{
		var now = timeProvider.GetUtcNow();

		return dbContext
			.MailboxCheckpoints.Where(checkpoint => checkpoint.Folder == folder)
			.ExecuteUpdateAsync(
				setters =>
					setters
						.SetProperty(checkpoint => checkpoint.LastProcessedUid, uid)
						.SetProperty(checkpoint => checkpoint.UpdatedAt, now),
				cancellationToken
			);
	}
}
