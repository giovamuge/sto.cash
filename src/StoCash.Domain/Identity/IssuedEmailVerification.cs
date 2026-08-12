namespace StoCash.Domain.Identity;

/// <summary>
/// A freshly issued email verification: the record to persist, and the one
/// copy of the token to put in the outgoing link. See <see cref="IssuedApiKey"/>
/// for why the two travel together.
/// </summary>
/// <param name="Verification">The record to persist.</param>
/// <param name="Token">Clear-text token for the link. Send once, never store.</param>
public readonly record struct IssuedEmailVerification(
	EmailVerificationToken Verification,
	string Token
);
