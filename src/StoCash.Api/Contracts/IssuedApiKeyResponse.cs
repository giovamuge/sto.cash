namespace StoCash.Api.Contracts;

/// <param name="Key">The key's stored metadata.</param>
/// <param name="Secret">
/// The full secret, returned by the create call and never again. StoCash keeps
/// only its digest, so there is no endpoint that can show it a second time.
/// </param>
public sealed record IssuedApiKeyResponse(ApiKeyResponse Key, string Secret);
