using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using StoCash.Api.Authentication;

namespace StoCash.Api.Authentication;

/// <summary>
/// Registers the one authentication scheme StoCash has, and the policies
/// endpoints can require.
/// </summary>
public static class AuthenticationServiceCollectionExtensions
{
	/// <summary>
	/// Requires a credential whose account has proven its email address. The
	/// point of verification is to gate the actions that involve money, so
	/// this exists to be applied to those.
	/// </summary>
	public const string VerifiedEmailPolicy = "VerifiedEmail";

	public static IServiceCollection AddStoCashAuthentication(this IServiceCollection services)
	{
		services
			.AddAuthentication(StoCashAuthenticationHandler.SchemeName)
			.AddScheme<AuthenticationSchemeOptions, StoCashAuthenticationHandler>(
				StoCashAuthenticationHandler.SchemeName,
				configureOptions: null
			);

		services
			.AddAuthorizationBuilder()
			.AddPolicy(
				VerifiedEmailPolicy,
				policy => policy.RequireClaim(StoCashClaims.EmailVerified, "true")
			)
			.AddScopePolicies();

		return services;
	}
}
