using System.Diagnostics.CodeAnalysis;
using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <summary>
/// The URL-facing name of each provider, mapped explicitly in both directions
/// rather than derived from the enum's own name. Two reasons: the route
/// segment becomes part of a public URL and of the redirect URI registered at
/// the provider, so it must not change if the enum member is ever renamed;
/// and an explicit switch keeps the request path free of any reflection over
/// enum metadata.
/// </summary>
public static class AuthProviderSlug
{
	public static string For(AuthProvider provider) =>
		provider switch
		{
			AuthProvider.Google => "google",
			AuthProvider.GitHub => "github",
			AuthProvider.Apple => "apple",
			_ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null),
		};

	/// <summary>
	/// Parses a route segment. Returns false for anything unrecognized, since
	/// an unknown segment is ordinary bad-request traffic.
	/// </summary>
	public static bool TryParse(string? slug, [NotNullWhen(true)] out AuthProvider? provider)
	{
		provider = slug?.ToLowerInvariant() switch
		{
			"google" => AuthProvider.Google,
			"github" => AuthProvider.GitHub,
			"apple" => AuthProvider.Apple,
			_ => null,
		};

		return provider is not null;
	}
}
