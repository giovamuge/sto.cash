using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Identity.Apple;
using StoCash.Identity.GitHub;
using StoCash.Identity.Google;

namespace StoCash.Identity.DependencyInjection;

/// <summary>
/// Composition root for the external identity providers.
///
/// A provider is registered only when its credentials are actually configured.
/// That is what makes "we only offer Google" a matter of leaving GitHub
/// unconfigured rather than a separate switch, and it means an unconfigured
/// provider is absent from the registry and fails closed instead of failing at
/// the redirect with an empty client id.
/// </summary>
public static class IdentityServiceCollectionExtensions
{
	public static IServiceCollection AddStoCashIdentity(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		// OAuthOptions itself is bound by the Application layer, which is where
		// it is consumed. This only reads the configuration to decide which
		// adapters are worth registering.
		var oauth =
			configuration.GetSection(OAuthOptions.SectionName).Get<OAuthOptions>()
			?? new OAuthOptions();

		if (oauth.Google.IsConfigured)
		{
			services
				.AddHttpClient<IExternalAuthProvider, GoogleAuthProvider>()
				.ConfigureHttpClient(ConfigureDefaults);
		}

		// Always registered, unlike sign-in: it reports IsConfigured itself, so
		// the mailbox flow can say "not offered here" instead of failing to
		// resolve.
		services
			.AddHttpClient<IGmailAuthorization, GoogleGmailAuthorization>()
			.ConfigureHttpClient(ConfigureDefaults);

		if (oauth.GitHub.IsConfigured)
		{
			services
				.AddHttpClient<IExternalAuthProvider, GitHubAuthProvider>()
				.ConfigureHttpClient(ConfigureDefaults);
		}

		if (oauth.Apple.IsConfigured)
		{
			services
				.AddHttpClient<IExternalAuthProvider, AppleAuthProvider>()
				.ConfigureHttpClient(ConfigureDefaults);
		}

		return services;
	}

	/// <summary>
	/// GitHub rejects requests without a User-Agent, and a timeout keeps a
	/// slow provider from holding a sign-in request open indefinitely.
	/// </summary>
	private static void ConfigureDefaults(HttpClient client)
	{
		client.Timeout = TimeSpan.FromSeconds(15);
		client.DefaultRequestHeaders.UserAgent.ParseAdd("StoCash");
	}
}
