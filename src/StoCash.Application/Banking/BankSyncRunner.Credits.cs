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
		// A renewed consent is a new connection to the same account, and its
		// first read goes back over days the old one already offered.
		var sameAccount = await dbContext
			.BankConnections.Where(other =>
				other.OwnerUserId == connection.OwnerUserId
				&& (
					other.AccountUid == connection.AccountUid
					|| (other.Iban != null && other.Iban == connection.Iban)
				)
			)
			.Select(other => other.Id)
			.ToListAsync(cancellationToken);

		// Days before this read's start are never read again: their digests go.
		await dbContext
			.BankCreditsSeen.Where(seen =>
				sameAccount.Contains(seen.BankConnectionId) && seen.BookingDate < from
			)
			.ExecuteDeleteAsync(cancellationToken);

		var known = (
			await dbContext
				.BankCreditsSeen.AsNoTracking()
				.Where(seen => sameAccount.Contains(seen.BankConnectionId))
				.Select(seen => seen.Fingerprint)
				.ToListAsync(cancellationToken)
		).ToHashSet(StringComparer.Ordinal);

		var offered = 0;
		var settled = 0;
		foreach (var (credit, fingerprint) in BankCreditFingerprint.Of(credits))
		{
			// A day this read did not ask for has no digest to be known by.
			if (credit.BookingDate < from || !known.Add(fingerprint))
			{
				continue;
			}

			offered++;
			// Before reconciling, so it is saved with the payment it settles: a
			// run stopped here never offers the same credit to another payment.
			dbContext.BankCreditsSeen.Add(
				BankCreditSeen.Record(connection.Id, fingerprint, credit.BookingDate)
			);
			var result = await reconciliation.ReconcileAsync(
				BankSignal.From(credit, connection),
				connection.OwnerUserId,
				cancellationToken
			);
			if (result.Outcome == ReconciliationOutcome.Matched)
			{
				settled++;
			}
		}

		return (offered, settled);
	}
}
