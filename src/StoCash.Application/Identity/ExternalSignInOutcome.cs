using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <param name="Result">Whether the sign-in completed.</param>
/// <param name="SessionToken">Clear-text session token, only on success.</param>
/// <param name="User">The signed-in account, only on success.</param>
/// <param name="ReturnUrl">Where to send the user next, when one was requested.</param>
/// <param name="HandoffCode">
/// For a sign-in the phone app started: the one-time code it trades for a
/// session (<see cref="AppSignInService"/>), in place of a session token.
/// </param>
public sealed record ExternalSignInOutcome(
	ExternalSignInResult Result,
	string? SessionToken,
	User? User,
	string? ReturnUrl,
	string? HandoffCode = null
)
{
	public static ExternalSignInOutcome Handoff(string code, User user) =>
		new(ExternalSignInResult.Success, null, user, null, code);

	public static ExternalSignInOutcome Success(string token, User user, string? returnUrl) =>
		new(ExternalSignInResult.Success, token, user, returnUrl);

	public static ExternalSignInOutcome Failed(ExternalSignInResult result) =>
		new(result, null, null, null);
}
