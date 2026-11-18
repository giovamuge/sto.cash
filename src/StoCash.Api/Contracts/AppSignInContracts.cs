namespace StoCash.Api.Contracts;

/// <summary>
/// What a provider's callback answers when the phone app started the sign-in:
/// a one-time code for the <c>stocash://auth</c> link, not a session.
/// </summary>
public sealed record AppHandoffResponse(string Handoff);

/// <param name="Code">The handoff code the link carried.</param>
/// <param name="Verifier">The PKCE verifier whose S256 challenge started the sign-in.</param>
public sealed record AppSignInExchangeRequest(string? Code, string? Verifier);
