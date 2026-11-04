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

		// Newest first: the request just created is the one being looked for.
		var payments = status is null
			? await db
				.Payments.AsNoTracking()
				.Where(payment => payment.OwnerUserId == ownerUserId)
				.OrderByDescending(payment => payment.CreatedAt)
				.ThenBy(payment => payment.Id)
				.ToListAsync()
			: await db
				.Payments.AsNoTracking()
				.Where(payment => payment.OwnerUserId == ownerUserId && payment.Status == status)
				.OrderByDescending(payment => payment.CreatedAt)
				.ThenBy(payment => payment.Id)
				.ToListAsync();

		return TypedResults.Ok(
			Paging.Of(payments, offset, limit).Select(PaymentResponse.FromDomain)
		);
	}
}
