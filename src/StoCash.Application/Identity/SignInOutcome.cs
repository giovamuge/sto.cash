using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <summary>
/// The result of a sign-in attempt. Every failure collapses into
/// <see cref="SignInResult.InvalidCredentials"/> on purpose: telling a caller
/// that the address exists but the password is wrong, or that the account has
/// no password because it signs in with Google, hands an attacker a way to
/// enumerate accounts.
/// </summary>
/// <param name="Result">Whether the attempt succeeded.</param>
/// <param name="SessionToken">
/// Clear-text session token, present only on success. Returned once and never
/// recoverable afterwards.
/// </param>
/// <param name="User">The signed-in account, present only on success.</param>
public sealed record SignInOutcome(SignInResult Result, string? SessionToken, User? User)
{
	public static SignInOutcome Success(string sessionToken, User user) =>
		new(SignInResult.Success, sessionToken, user);

	public static SignInOutcome InvalidCredentials() =>
		new(SignInResult.InvalidCredentials, null, null);
}
