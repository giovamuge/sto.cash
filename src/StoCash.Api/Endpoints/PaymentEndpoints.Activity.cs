using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payments;

namespace StoCash.Api.Endpoints;

/// <summary>
/// What happened on a payment's public link, read by its owner. Split from the
/// payment routes because it answers a different question — not "what is the
/// state of this payment" but "did the link I sent reach anyone".
/// </summary>
public static partial class PaymentEndpoints
{
	/// <summary>
	/// What happened on this payment's public link, newest first. Owner-scoped
	/// like everything else here: the events belong to the payment, and the
	/// payment belongs to one account.
	/// </summary>
	private static async Task<IResult> ActivityAsync(
		Guid id,
		int? limit,
		string? cursor,
		ClaimsPrincipal principal,
		PaymentService payments,
		HttpResponse response,
		CancellationToken cancellationToken
	)
	{
		if (!Paging.TryRead(limit, null, cursor, out var page))
		{
			return Paging.InvalidCursor();
		}

		var events = await payments.ListActivityAsync(
			principal.RequireUserId(),
			id,
			page,
			cancellationToken
		);
		return events is null
			? TypedResults.NotFound()
			: Paging.Respond(events, response, PaymentLinkEventResponse.FromDomain);
	}
}
