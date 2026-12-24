using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Codes;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Payment codes: one per kind of order, each with a public link that creates
/// payments of it. Switched off rather than deleted, since payments point at them.
/// </summary>
public static class PaymentCodeEndpoints
{
	public static IEndpointRouteBuilder MapPaymentCodeEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/payment-codes")
			.WithTags("Payment codes")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Payments);

		group.MapPost("/", CreateAsync).RequireVerifiedEmail();
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapPut("/{id:guid}", UpdateAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		SavePaymentCodeRequest request,
		ClaimsPrincipal principal,
		PaymentCodeService service,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var created = await service.TryCreateAsync(
			principal.RequireUserId(),
			request.Code,
			request.ToTerms(),
			request.IsActive,
			cancellationToken
		);

		return created.IsValid
			? TypedResults.Created(
				$"/payment-codes/{created.Value!.Id}",
				PaymentCodeResponse.FromDomain(created.Value, timeProvider.GetUtcNow())
			)
			: ApiProblem.Invalid(created.Problem);
	}

	private static async Task<IResult> ListAsync(
		int? limit,
		string? cursor,
		ClaimsPrincipal principal,
		PaymentCodeService service,
		TimeProvider timeProvider,
		HttpResponse response,
		CancellationToken cancellationToken
	)
	{
		if (!Paging.TryRead(limit, null, cursor, out var page))
		{
			return Paging.InvalidCursor();
		}

		var codes = await service.ListAsync(principal.RequireUserId(), page, cancellationToken);
		var now = timeProvider.GetUtcNow();
		return Paging.Respond(codes, response, code => PaymentCodeResponse.FromDomain(code, now));
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentCodeService service,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var code = await service.GetAsync(principal.RequireUserId(), id, cancellationToken);
		return code is null
			? TypedResults.NotFound()
			: TypedResults.Ok(PaymentCodeResponse.FromDomain(code, timeProvider.GetUtcNow()));
	}

	private static async Task<IResult> UpdateAsync(
		Guid id,
		SavePaymentCodeRequest request,
		ClaimsPrincipal principal,
		PaymentCodeService service,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var updated = await service.TryUpdateAsync(
			principal.RequireUserId(),
			id,
			request.Code,
			request.ToTerms(),
			request.IsActive,
			cancellationToken
		);

		if (updated is null)
		{
			return TypedResults.NotFound();
		}

		return updated.IsValid
			? TypedResults.Ok(
				PaymentCodeResponse.FromDomain(updated.Value!, timeProvider.GetUtcNow())
			)
			: ApiProblem.Invalid(updated.Problem);
	}
}
