using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payouts;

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
		PayoutAccountService service
	)
	{
		try
		{
			var account = await service.CreateAsync(
				principal.RequireUserId(),
				request.DisplayName,
				request.ToDetails()
			);

			return TypedResults.Created(
				$"/payout-accounts/{account.Id}",
				PayoutAccountResponse.FromDomain(account)
			);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	private static async Task<IResult> UpdateAsync(
		Guid id,
		CreatePayoutAccountRequest request,
		ClaimsPrincipal principal,
		PayoutAccountService service
	)
	{
		try
		{
			var account = await service.UpdateAsync(
				principal.RequireUserId(),
				id,
				request.DisplayName,
				request.ToDetails()
			);

			return account is null
				? TypedResults.NotFound()
				: TypedResults.Ok(PayoutAccountResponse.FromDomain(account));
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	private static async Task<IResult> ListAsync(
		ClaimsPrincipal principal,
		PayoutAccountService service
	)
	{
		var accounts = await service.ListAsync(principal.RequireUserId());
		return TypedResults.Ok(accounts.Select(PayoutAccountResponse.FromDomain));
	}

	private static async Task<IResult> SetDefaultAsync(
		Guid id,
		ClaimsPrincipal principal,
		PayoutAccountService service
	)
	{
		var moved = await service.SetDefaultAsync(principal.RequireUserId(), id);
		return moved ? TypedResults.NoContent() : TypedResults.NotFound();
	}

	private static async Task<IResult> DeleteAsync(
		Guid id,
		ClaimsPrincipal principal,
		PayoutAccountService service
	)
	{
		var deleted = await service.DeleteAsync(principal.RequireUserId(), id);
		return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
	}
}
