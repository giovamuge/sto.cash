using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Application.Reconciliation;
using StoCash.Application.Webhooks;
using StoCash.Domain.Banking;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Banking;

/// <summary>
/// One read of every connected account that is due, then the webhooks it
/// caused — the shape of <c>EmailIngestionRunner.RunOnceAsync</c>: it does the
/// work once and returns, and the operating system's timer is the schedule.
///
/// Each incoming credit becomes the same signal an email does and goes
/// through the same <see cref="ReconciliationService"/> (docs/PRODUCT.md §4:
/// no second matching engine). Nothing of the account's history is stored:
/// a credit is read, offered to reconciliation once (<see cref="BankCreditSeen"/>),
/// and dropped.
///
/// One account failing to read does not stop the others; it is counted, and
/// the run reports it.
/// </summary>
public sealed partial class BankSyncRunner(
	StoCashDbContext dbContext,
	IBankFeed feed,
	ReconciliationService reconciliation,
	PaymentCallbackDelivery callbacks,
	TimeProvider timeProvider,
	IOptions<BankingOptions> options,
	ILogger<BankSyncRunner> logger
)
{
	public async Task<BankSyncOutcome> RunOnceAsync(CancellationToken cancellationToken = default)
	{
		if (!feed.IsConfigured)
		{
			return BankSyncOutcome.NotConfigured;
		}

		var ids = await dbContext
			.BankConnections.AsNoTracking()
			.Where(connection => connection.DisconnectedAt == null)
			.OrderBy(connection => connection.LastSyncedAt)
			.Select(connection => connection.Id)
			.ToListAsync(cancellationToken);

		var outcome = new BankSyncOutcome();
		foreach (var id in ids)
		{
			outcome = outcome.Add(await SyncAsync(id, cancellationToken));
			dbContext.ChangeTracker.Clear();
		}

		await callbacks.DeliverPendingAsync(cancellationToken);
		logger.LogInformation(
			"Bank sync: {Read} read, {Credits} credits, {Settled} settled, {Ended} consents ended, {Failed} failed",
			outcome.Read,
			outcome.Credits,
			outcome.Settled,
			outcome.Ended,
			outcome.Failed
		);
		return outcome;
	}

	private async Task<BankSyncOutcome> SyncAsync(Guid id, CancellationToken cancellationToken)
	{
		var connection = await dbContext.BankConnections.SingleAsync(
			candidate => candidate.Id == id,
			cancellationToken
		);
		var now = timeProvider.GetUtcNow();

		if (now >= connection.ValidUntil)
		{
			connection.Disconnect(now, BankDisconnectReason.ConsentExpired);
			await dbContext.SaveChangesAsync(cancellationToken);
			return new BankSyncOutcome(Ended: 1);
		}

		if (!connection.IsDueForSync(now, options.Value.MinSyncInterval))
		{
			return new BankSyncOutcome();
		}

		var from = connection.ReadFrom(options.Value.Lookback);
		BankRead read;
		try
		{
			read = await feed.ReadCreditsAsync(connection.AccountUid, from, cancellationToken);
		}
		catch (HttpRequestException ex)
		{
			logger.LogWarning(ex, "Bank connection {ConnectionId} could not be read", id);
			return new BankSyncOutcome(Failed: 1);
		}

		if (read.ConsentEnded)
		{
			connection.Disconnect(now, BankDisconnectReason.ConsentRevoked);
			await dbContext.SaveChangesAsync(cancellationToken);
			return new BankSyncOutcome(Ended: 1);
		}

		var (offered, settled) = await OfferAsync(
			connection,
			read.Credits,
			from,
			cancellationToken
		);
		connection.RecordSync(now);
		await dbContext.SaveChangesAsync(cancellationToken);
		return new BankSyncOutcome(Read: 1, Credits: offered, Settled: settled);
	}
}
