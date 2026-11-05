using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Application.Identity;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Deleting one's own account. The id comes from the authenticated principal
/// only, so there is nothing in the route to point at somebody else.
///
/// A session may do it; an API key may not. A key is a credential handed to a
/// script or a third party, and the one thing it must never be able to do is
/// erase the account that issued it — a leaked key would otherwise be a way
/// to destroy someone's records.
/// </summary>
public static class AccountEndpoints
{
	public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapDelete("/auth/me", DeleteAsync).WithTags("Auth").RequireAuthorization();

		return app;
	}

	private static async Task<IResult> DeleteAsync(
		ClaimsPrincipal principal,
		AccountDeletionService accounts,
		CancellationToken cancellationToken
	)
	{
		if (
			principal.FindFirstValue(StoCashClaims.CredentialKind) != nameof(CredentialKind.Session)
		)
		{
			return TypedResults.Forbid();
		}

		await accounts.DeleteAsync(principal.RequireUserId(), cancellationToken);
		return TypedResults.NoContent();
	}
}
