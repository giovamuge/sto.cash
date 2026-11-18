using System.Text.Json.Serialization;

namespace StoCash.Identity.Json;

/// <summary>
/// Source-generated serialization for every provider response this assembly
/// reads.
///
/// Reflection-based deserialization is the single easiest way to reintroduce
/// the Native AOT problem these adapters exist to avoid, so the generator is
/// not optional here: without it, trimming would silently drop the property
/// setters and every response would come back empty.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(GoogleTokenResponse))]
[JsonSerializable(typeof(GoogleIdTokenPayload))]
[JsonSerializable(typeof(GitHubTokenResponse))]
[JsonSerializable(typeof(GitHubUserResponse))]
[JsonSerializable(typeof(GitHubEmailResponse[]))]
[JsonSerializable(typeof(AppleIdTokenPayload))]
internal sealed partial class OAuthJsonContext : JsonSerializerContext;
