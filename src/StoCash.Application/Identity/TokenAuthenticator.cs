using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Resolves a presented bearer credential into whoever is making the request.
/// This runs on every authenticated request, so it is the one path worth
/// keeping tight.
///
/// The credential's prefix decides which store to ask, so a request costs two
/// indexed lookups (the credential, then its user) rather than a probe of
/// every credential table. Returning
/// null for anything unrecognized keeps a malformed header — routine traffic
/// on any public endpoint — off the exception path.
/// </summary>
public sealed class TokenAuthenticator(
	UserStore users,
	UserSessionStore sessions,
	ApiClientStore apiClients,
	TimeProvider timeProvider,
	IOptions<AuthOptions> options
)
{
	public Task<AuthenticatedPrincipal?> AuthenticateAsync(
		string credential,
		CancellationToken cancellationToken = default
	)
	{
		if (credential.StartsWith(CredentialToken.SessionPrefix, StringComparison.Ordinal))
		{
			return AuthenticateSessionAsync(credential, cancellationToken);
		}

		if (credential.StartsWith(CredentialToken.ApiKeyPrefix, StringComparison.Ordinal))
		{
			return AuthenticateApiKeyAsync(credential, cancellationToken);
		}

		return Task.FromResult<AuthenticatedPrincipal?>(null);
	}

	private async Task<AuthenticatedPrincipal?> AuthenticateSessionAsync(
		string credential,
		CancellationToken cancellationToken
	)
	{
		if (!CredentialToken.TryHash(credential, out var tokenHash))
		{
			return null;
		}

		var session = await sessions.FindByTokenHashAsync(tokenHash, cancellationToken);
		var now = timeProvider.GetUtcNow();

		if (session is null || !session.IsActive(now))
		{
			return null;
		}

		var user = await users.FindByIdAsync(session.UserId, cancellationToken);
		if (user is null)
		{
			return null;
		}

		// Slide reports whether the deadline moved enough to be worth a write,
		// so a busy client does not turn every request into one.
		if (session.Slide(now, options.Value.SessionIdleLifetime, options.Value.LastUsedResolution))
		{
			await sessions.UpdateAsync(session, cancellationToken);
		}

		return AuthenticatedPrincipal.FromSession(user);
	}

	private async Task<AuthenticatedPrincipal?> AuthenticateApiKeyAsync(
		string credential,
		CancellationToken cancellationToken
	)
	{
		if (!CredentialToken.TryHash(credential, out var secretHash))
		{
			return null;
		}

		var client = await apiClients.FindBySecretHashAsync(secretHash, cancellationToken);
		var now = timeProvider.GetUtcNow();

		if (client is null || !client.IsActive(now))
		{
			return null;
		}

		var owner = await users.FindByIdAsync(client.OwnerUserId, cancellationToken);
		if (owner is null)
		{
			return null;
		}

		if (client.TouchLastUsed(now, options.Value.LastUsedResolution))
		{
			await apiClients.UpdateAsync(client, cancellationToken);
		}

		return AuthenticatedPrincipal.FromApiKey(owner, client);
	}
}
