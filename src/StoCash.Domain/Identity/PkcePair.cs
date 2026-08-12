namespace StoCash.Domain.Identity;

/// <summary>
/// The two halves of a PKCE exchange.
/// </summary>
/// <param name="Verifier">
/// Kept server-side until the code is exchanged, then sent straight to the
/// provider's token endpoint. It must never travel through the browser.
/// </param>
/// <param name="Challenge">
/// The hash sent on the authorization request, which is what makes an
/// intercepted authorization code unusable on its own.
/// </param>
public readonly record struct PkcePair(string Verifier, string Challenge);
