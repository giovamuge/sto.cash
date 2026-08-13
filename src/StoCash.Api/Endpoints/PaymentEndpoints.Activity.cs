using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

/// <summary>
/// What happened on a payment's public link, read by its owner. Split from the
/// payment routes because it answers a different question — not "what is the
/// state of this payment" but "did the link I sent reach anyone".
/// </summary>
public static partial class PaymentEndpoints
{
	/// <summary>
	/// What happened on this payment's public link. Owner-scoped like
	/// everything else here: the events belong to the payment, and the
	/// payment belongs to one account.
	/// </summary>
	private static async Task<IResult> ActivityAsync(
		Guid id,
		ClaimsPrincipal principal,
		StoCashDbContext db
	)
	{
		var ownerUserId = principal.RequireUserId();

		var owned = await db.Payments.AnyAsync(payment =>
			payment.Id == id && payment.OwnerUserId == ownerUserId
		);

		if (!owned)
		{
			return TypedResults.NotFound();
		}

		var events = await db.PaymentLinkEvents.Where(link => link.PaymentId == id).ToListAsync();

		// Newest first, client-side: SQLite/EF Core cannot translate ORDER BY
		// on a DateTimeOffset column.
		events.Sort(static (left, right) => right.OccurredAt.CompareTo(left.OccurredAt));

		return TypedResults.Ok(events.Select(PaymentLinkEventResponse.FromDomain));
	}
}
