using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using StoCash.Application.Identity;

namespace StoCash.Api.Authentication;

/// <summary>
/// Turns an opaque bearer credential into a <see cref="ClaimsPrincipal"/>.
///
/// Written by hand rather than composed from a shipped handler because the
/// shipped ones are the "Other Authentication" row of ASP.NET Core's Native
/// AOT compatibility table — unsupported. This one carries no ticket format
/// and no encryption, so it never touches Data Protection: authentication is
/// a hash and an indexed lookup, verified to publish AOT-clean.
/// </summary>
public sealed class StoCashAuthenticationHandler(
	IOptionsMonitor<AuthenticationSchemeOptions> options,
	ILoggerFactory logger,
	UrlEncoder encoder,
	TokenAuthenticator authenticator
) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
	public const string SchemeName = "StoCash";

	private const string BearerPrefix = "Bearer ";

	protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		if (!TryReadBearer(out var credential))
		{
			// No credential at all is not a failure: anonymous endpoints are
			// reached this way, and reporting failure would log noise for
			// every unauthenticated request.
			return AuthenticateResult.NoResult();
		}

		var principal = await authenticator.AuthenticateAsync(credential, Context.RequestAborted);
		if (principal is null)
		{
			return AuthenticateResult.Fail("Invalid or expired credential.");
		}

		var ticket = new AuthenticationTicket(BuildPrincipal(principal), Scheme.Name);
		return AuthenticateResult.Success(ticket);
	}

	protected override Task HandleChallengeAsync(AuthenticationProperties properties)
	{
		Response.Headers.WWWAuthenticate = $"Bearer realm=\"{Scheme.Name}\"";
		return base.HandleChallengeAsync(properties);
	}

	private bool TryReadBearer(out string credential)
	{
		string? header = Request.Headers.Authorization;

		if (header is null || !header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
		{
			credential = string.Empty;
			return false;
		}

		credential = header[BearerPrefix.Length..].Trim();
		return credential.Length > 0;
	}

	private ClaimsPrincipal BuildPrincipal(AuthenticatedPrincipal principal)
	{
		var claims = new List<Claim>(4 + principal.Scopes.Count)
		{
			new(ClaimTypes.NameIdentifier, principal.UserId.ToString()),
			new(ClaimTypes.Email, principal.Email),
			new(StoCashClaims.EmailVerified, principal.IsEmailVerified ? "true" : "false"),
			new(StoCashClaims.CredentialKind, principal.Kind.ToString()),
		};

		if (principal.ApiClientId is { } apiClientId)
		{
			claims.Add(new Claim(StoCashClaims.ApiClientId, apiClientId.ToString()));
		}

		foreach (var scope in principal.Scopes)
		{
			claims.Add(new Claim(StoCashClaims.Scope, scope));
		}

		return new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name, ClaimTypes.Email, null));
	}
}
