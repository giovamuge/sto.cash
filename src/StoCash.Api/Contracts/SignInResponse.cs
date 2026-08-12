namespace StoCash.Api.Contracts;

/// <param name="Token">
/// The session token, to be sent as <c>Authorization: Bearer</c>. Returned
/// exactly once — StoCash stores only its digest and cannot reissue it.
/// </param>
/// <param name="User">The account that just signed in.</param>
public sealed record SignInResponse(string Token, UserResponse User);
