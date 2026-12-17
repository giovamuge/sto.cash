using System.Security.Claims;
using StoCash.Application.Identity;

namespace StoCash.Api.Authentication;

/// <summary>
/// Reads back what <see cref="StoCashAuthenticationHandler"/> put on the
/// principal, so endpoints never parse claim strings themselves.
/// </summary>
public static class ClaimsPrincipalExtensions
{
	/// <summary>
	/// The account making the request. Throws when called on an anonymous
	/// principal: that is a routing mistake — the endpoint should have
	/// required authorization — and not a condition to handle at runtime.
	/// </summary>
	public static Guid RequireUserId(this ClaimsPrincipal principal)
	{
		var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

		return Guid.TryParse(value, out var userId)
			? userId
			: throw new InvalidOperationException(
				"The request reached an authenticated handler without a user id."
			);
	}

	/// <summary>Whether the credential is a test-mode API key.</summary>
	public static bool IsTestMode(this ClaimsPrincipal principal) =>
		principal.HasClaim(StoCashClaims.TestMode, "true");

	public static bool IsEmailVerified(this ClaimsPrincipal principal) =>
		principal.HasClaim(StoCashClaims.EmailVerified, "true");

	/// <summary>
	/// Whether the presented credential may reach a capability. A credential
	/// carrying no scope claims is unrestricted, matching
	/// <see cref="AuthenticatedPrincipal.HasScope"/>.
	/// </summary>
	public static bool HasScope(this ClaimsPrincipal principal, string scope)
	{
		var granted = principal.FindAll(StoCashClaims.Scope).ToList();

		return granted.Count == 0
			|| granted.Exists(claim =>
				string.Equals(claim.Value, scope, StringComparison.OrdinalIgnoreCase)
			);
	}
}
