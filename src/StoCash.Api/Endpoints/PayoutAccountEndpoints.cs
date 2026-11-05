using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payouts;
using StoCash.Application.Validation;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Where the owner's money should arrive. Every route is scoped to the caller,
/// and an account belonging to someone else answers exactly like one that does
/// not exist.
/// </summary>
public static partial class PayoutAccountEndpoints
{
	public static IEndpointRouteBuilder MapPayoutAccountEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/payout-accounts")
			.WithTags("Payout accounts")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Accounts);

		group.MapPost("/", CreateAsync).RequireVerifiedEmail();
		group.MapGet("/", ListAsync);
		group.MapPut("/{id:guid}", UpdateAsync);
		group.MapPost("/{id:guid}/default", SetDefaultAsync);
		group.MapDelete("/{id:guid}", DeleteAsync);
		MapDetection(group);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreatePayoutAccountRequest request,
		ClaimsPrincipal principal,
		PayoutAccountService service,
		CancellationToken cancellationToken
	)
	{
		var created = await Validated.RunAsync(() =>
			service.CreateAsync(
				principal.RequireUserId(),
				request.DisplayName,
				request.ToDetails(),
				cancellationToken
			)
		);

		return created.IsValid
			? TypedResults.Created(
				$"/payout-accounts/{created.Value!.Id}",
				PayoutAccountResponse.FromDomain(created.Value)
			)
			: ApiProblem.Invalid(created.Problem);
	}

	private static async Task<IResult> UpdateAsync(
		Guid id,
		CreatePayoutAccountRequest request,
		ClaimsPrincipal principal,
		PayoutAccountService service,
		CancellationToken cancellationToken
	)
	{
		var updated = await Validated.RunAsync(() =>
			service.UpdateAsync(
				principal.RequireUserId(),
				id,
				request.DisplayName,
				request.ToDetails(),
				cancellationToken
			)
		);

		if (!updated.IsValid)
		{
			return ApiProblem.Invalid(updated.Problem);
		}

		return updated.Value is { } account
			? TypedResults.Ok(PayoutAccountResponse.FromDomain(account))
			: TypedResults.NotFound();
	}

	private static async Task<IResult> ListAsync(
		ClaimsPrincipal principal,
		PayoutAccountService service,
		CancellationToken cancellationToken
	)
	{
		var accounts = await service.ListAsync(principal.RequireUserId(), cancellationToken);
		return TypedResults.Ok(accounts.Select(PayoutAccountResponse.FromDomain).ToArray());
	}

	private static async Task<IResult> SetDefaultAsync(
		Guid id,
		ClaimsPrincipal principal,
		PayoutAccountService service,
		CancellationToken cancellationToken
	)
	{
		var moved = await service.SetDefaultAsync(principal.RequireUserId(), id, cancellationToken);
		return moved ? TypedResults.NoContent() : TypedResults.NotFound();
	}

	private static async Task<IResult> DeleteAsync(
		Guid id,
		ClaimsPrincipal principal,
		PayoutAccountService service,
		CancellationToken cancellationToken
	)
	{
		var deleted = await service.DeleteAsync(principal.RequireUserId(), id, cancellationToken);
		return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
	}
}
