using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

/// <summary>The owner's list of payments.</summary>
public static partial class PaymentEndpoints
{
	/// <summary>
	/// Written as two complete queries rather than one composed conditionally.
	/// A query built up across statements cannot be statically analysed, which
	/// is what EF's precompilation — and therefore any future Native AOT
	/// build — requires.
	/// </summary>
	private static async Task<IResult> ListAsync(
		PaymentStatus? status,
		int? offset,
		int? limit,
		ClaimsPrincipal principal,
		StoCashDbContext db
	)
	{
		var ownerUserId = principal.RequireUserId();

		var payments = status is null
			? await db.Payments.Where(payment => payment.OwnerUserId == ownerUserId).ToListAsync()
			: await db
				.Payments.Where(payment =>
					payment.OwnerUserId == ownerUserId && payment.Status == status
				)
				.ToListAsync();

		// Newest first: the request just created is the one being looked for.
		// Sorted here because SQLite cannot ORDER BY a DateTimeOffset column.
		payments.Sort(static (left, right) => right.CreatedAt.CompareTo(left.CreatedAt));

		return TypedResults.Ok(
			Paging.Of(payments, offset, limit).Select(PaymentResponse.FromDomain)
		);
	}
}
