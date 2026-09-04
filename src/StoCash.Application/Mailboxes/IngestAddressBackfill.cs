using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Fills in the ingest local part of mailboxes the schema migration created.
///
/// The migration built one <c>ConnectedMailbox</c> per distinct (owner,
/// address) pair out of the old per-source MailboxAddress column, but it could
/// not derive their addresses: the derivation is an HMAC keyed on
/// <c>Ingest:ServerKey</c>, and SQL has neither the function nor the key. So
/// the column was left empty and this fills it afterwards, from the same id
/// the migration assigned.
///
/// Idempotent by construction — it only ever looks at empty local parts — so it
/// runs on every start and stops doing anything after the first.
/// </summary>
public sealed class IngestAddressBackfill(
	StoCashDbContext dbContext,
	IngestAddressFactory addresses,
	ILogger<IngestAddressBackfill> logger
)
{
	public async Task RunAsync(CancellationToken cancellationToken = default)
	{
		// A SelfHosted instance configures no ingest domain or key, and needs
		// no addresses: the operator owns the mailbox.
		if (!addresses.IsConfigured)
		{
			return;
		}

		var pending = await dbContext
			.ConnectedMailboxes.Where(mailbox => mailbox.IngestLocalPart == "")
			.ToListAsync(cancellationToken);

		if (pending.Count == 0)
		{
			return;
		}

		foreach (var mailbox in pending)
		{
			addresses.TryBackfill(mailbox);
		}

		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogInformation(
			"Derived ingest addresses for {Count} migrated mailbox(es)",
			pending.Count
		);
	}
}
