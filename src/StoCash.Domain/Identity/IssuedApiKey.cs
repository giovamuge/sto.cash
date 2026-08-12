namespace StoCash.Domain.Identity;

/// <summary>
/// A freshly minted API key: the entity to persist, and the one and only copy
/// of the secret to hand back to the caller. Pairing them in a return value
/// makes it structurally obvious that the secret is available exactly once —
/// the entity alone can never produce it again.
/// </summary>
/// <param name="Client">The record to persist.</param>
/// <param name="Secret">Clear-text key. Show once, never store.</param>
public readonly record struct IssuedApiKey(ApiClient Client, string Secret);
