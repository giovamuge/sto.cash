using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payments;
using StoCash.Domain.Payments;

namespace StoCash.Api.Endpoints;

/// <summary>The owner's list of payments.</summary>
public static partial class PaymentEndpoints
{
	/// <summary>Newest first: the request just created is the one being looked for.</summary>
	private static async Task<IResult> ListAsync(
		PaymentStatus? status,
		int? offset,
		int? limit,
		string? cursor,
		ClaimsPrincipal principal,
		PaymentService payments,
		HttpResponse response,
		CancellationToken cancellationToken
	)
	{
		if (!Paging.TryRead(limit, offset, cursor, out var page))
		{
			return Paging.InvalidCursor();
		}

		var listed = await payments.ListAsync(
			principal.RequireUserId(),
			status,
			page,
			principal.IsTestMode(),
			cancellationToken
		);
		return Paging.Respond(listed, response, PaymentResponse.FromDomain);
	}
}
