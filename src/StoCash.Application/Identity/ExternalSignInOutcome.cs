using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <param name="Result">Whether the sign-in completed.</param>
/// <param name="SessionToken">Clear-text session token, only on success.</param>
/// <param name="User">The signed-in account, only on success.</param>
/// <param name="ReturnUrl">Where to send the user next, when one was requested.</param>
public sealed record ExternalSignInOutcome(
	ExternalSignInResult Result,
	string? SessionToken,
	User? User,
	string? ReturnUrl
)
{
	public static ExternalSignInOutcome Success(string token, User user, string? returnUrl) =>
		new(ExternalSignInResult.Success, token, user, returnUrl);

	public static ExternalSignInOutcome Failed(ExternalSignInResult result) =>
		new(result, null, null, null);
}
