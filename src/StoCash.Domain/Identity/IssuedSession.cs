namespace StoCash.Domain.Identity;

/// <summary>
/// A freshly minted session: the entity to persist, and the one and only copy
/// of the token to return to the caller. See <see cref="IssuedApiKey"/> for
/// why the two travel together.
/// </summary>
/// <param name="Session">The record to persist.</param>
/// <param name="Token">Clear-text session token. Return once, never store.</param>
public readonly record struct IssuedSession(UserSession Session, string Token);
