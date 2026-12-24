using Microsoft.EntityFrameworkCore;
using StoCash.Application.Reconciliation;
using StoCash.Domain.Banking;

namespace StoCash.Application.Banking;

/// <summary>Offering one read's credits to reconciliation, each once.</summary>
public sealed partial class BankSyncRunner
{
	/// <returns>How many credits were new, and how many of those settled a payment.</returns>
	private async Task<(int Offered, int Settled)> OfferAsync(
		BankConnection connection,
		IReadOnlyList<BankCredit> credits,
		DateOnly from,
		CancellationToken cancellationToken
	)
	{
		// Days before this read's start are never read again: their digests go.
		await dbContext
			.BankCreditsSeen.Where(seen =>
				seen.BankConnectionId == connection.Id && seen.BookingDate < from
			)
			.ExecuteDeleteAsync(cancellationToken);

		var known = (
			await dbContext
				.BankCreditsSeen.AsNoTracking()
				.Where(seen => seen.BankConnectionId == connection.Id)
				.Select(seen => seen.Fingerprint)
				.ToListAsync(cancellationToken)
		).ToHashSet(StringComparer.Ordinal);

		var offered = 0;
		var settled = 0;
		foreach (var (credit, fingerprint) in BankCreditFingerprint.Of(credits))
		{
			if (!known.Add(fingerprint))
			{
				continue;
			}

			offered++;
			var result = await reconciliation.ReconcileAsync(
				BankSignal.From(credit, connection),
				connection.OwnerUserId,
				cancellationToken
			);
			if (result.Outcome == ReconciliationOutcome.Matched)
			{
				settled++;
			}

			dbContext.BankCreditsSeen.Add(
				BankCreditSeen.Record(connection.Id, fingerprint, credit.BookingDate)
			);
		}

		return (offered, settled);
	}
}
