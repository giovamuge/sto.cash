using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Wallet;

namespace StoCash.Api.Endpoints;

/// <summary>
/// A payout account as an Apple Wallet pass: a generic pass — a ticket, not a
/// payment card — carrying the account's QR. Offered only when the operator
/// configured a Pass Type ID certificate; the app asks /wallet/status before
/// showing the "Add to Apple Wallet" button, so it never shows one that fails.
/// </summary>
public static class WalletEndpoints
{
	private const string PassMediaType = "application/vnd.apple.pkpass";

	public static IEndpointRouteBuilder MapWalletEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapGet("/wallet/status", GetStatus)
			.WithTags("Wallet")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Accounts);
		app.MapGet("/payout-accounts/{id:guid}/wallet-pass", GetPassAsync)
			.WithTags("Wallet")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Accounts);

		return app;
	}

	private static IResult GetStatus(WalletPassService service) =>
		TypedResults.Ok(new WalletStatusResponse(service.IsAvailable));

	private static async Task<IResult> GetPassAsync(
		Guid id,
		ClaimsPrincipal principal,
		WalletPassService service,
		CancellationToken cancellationToken
	)
	{
		var outcome = await service.CreateAsync(principal.RequireUserId(), id, cancellationToken);
		return outcome.Status switch
		{
			WalletPassStatus.Created => TypedResults.File(
				outcome.Pass!,
				PassMediaType,
				$"stocash-{id:N}.pkpass"
			),
			WalletPassStatus.NotFound => TypedResults.NotFound(),
			WalletPassStatus.NoCode => ApiProblem.Conflict(
				"no_code",
				"This account has nothing a payer could scan."
			),
			_ => TypedResults.StatusCode(StatusCodes.Status501NotImplemented),
		};
	}
}
