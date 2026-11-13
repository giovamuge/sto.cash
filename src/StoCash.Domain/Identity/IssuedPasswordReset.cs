namespace StoCash.Domain.Identity;

/// <summary>
/// A freshly issued password reset: the record to persist, and the one copy of
/// the token to put in the outgoing link. See <see cref="IssuedApiKey"/> for
/// why the two travel together.
/// </summary>
/// <param name="Reset">The record to persist.</param>
/// <param name="Token">Clear-text token for the link. Send once, never store.</param>
public readonly record struct IssuedPasswordReset(PasswordResetToken Reset, string Token);
