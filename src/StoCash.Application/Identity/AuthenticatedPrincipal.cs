using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <summary>
/// Who is making a request, resolved from whichever credential they presented.
/// A session and an API key land on the same shape deliberately: everything
/// downstream cares about the user, not how they proved they are that user.
/// </summary>
/// <param name="UserId">The account acting, in both credential kinds.</param>
/// <param name="Email">Their address, for logging and display.</param>
/// <param name="IsEmailVerified">
/// Whether the address was proven. Carried here so an endpoint can require it
/// without a second query.
/// </param>
/// <param name="Kind">Which credential was presented.</param>
/// <param name="ApiClientId">The key used, when the credential was one.</param>
/// <param name="Scopes">
/// What the credential may reach. Empty means unrestricted — a session always
/// is, and so is an API key issued without scopes.
/// </param>
/// <param name="IsTest">A test-mode API key: it reaches only test payments.</param>
public sealed record AuthenticatedPrincipal(
	Guid UserId,
	string Email,
	bool IsEmailVerified,
	CredentialKind Kind,
	Guid? ApiClientId,
	IReadOnlyList<string> Scopes,
	bool IsTest = false
)
{
	public static AuthenticatedPrincipal FromSession(User user) =>
		new(user.Id, user.Email, user.IsEmailVerified, CredentialKind.Session, null, []);

	public static AuthenticatedPrincipal FromApiKey(User owner, ApiClient client) =>
		new(
			owner.Id,
			owner.Email,
			owner.IsEmailVerified,
			CredentialKind.ApiKey,
			client.Id,
			client.Scopes,
			client.IsTest
		);

	/// <summary>
	/// Whether this principal may reach a capability. An empty scope list is
	/// unrestricted, matching <see cref="ApiClient.HasScope"/>.
	/// </summary>
	public bool HasScope(string scope) =>
		Scopes.Count == 0 || Scopes.Contains(scope, StringComparer.OrdinalIgnoreCase);
}
