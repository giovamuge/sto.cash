namespace StoCash.Api.Contracts;

public sealed record ForgotPasswordRequest(string Email);

/// <param name="Token">The token from the emailed link.</param>
/// <param name="Password">The new password; the same rule as at sign-up.</param>
public sealed record ResetPasswordRequest(string Token, string Password);
