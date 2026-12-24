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
	public static IServiceCollection AddStoCashAuthentication(this IServiceCollection services)
	{
		services
			.AddAuthentication(StoCashAuthenticationHandler.SchemeName)
			.AddScheme<AuthenticationSchemeOptions, StoCashAuthenticationHandler>(
				StoCashAuthenticationHandler.SchemeName,
				configureOptions: null
			);

		// Verification is checked per endpoint (VerifiedEmail), not as a
		// policy: a policy can only answer with a bare 403.
		services.AddAuthorizationBuilder().AddScopePolicies().SetTestModeDefaultPolicy();

		return services;
	}
}
