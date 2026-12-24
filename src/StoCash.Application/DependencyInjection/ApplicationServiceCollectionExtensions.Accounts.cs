using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Configuration;
using StoCash.Application.Identity;

namespace StoCash.Application.DependencyInjection;

/// <summary>Accounts: signing up and in, proving an address, API keys.</summary>
public static partial class ApplicationServiceCollectionExtensions
{
	private static IServiceCollection AddAccounts(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services
			.AddOptions<AuthOptions>()
			.Bind(configuration.GetSection(AuthOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<OAuthOptions>()
			.Bind(configuration.GetSection(OAuthOptions.SectionName))
			.ValidateOnStart();

		services.AddSingleton<ExternalAuthProviderRegistry>();
		services.AddScoped<ExternalSignInService>();
		services.AddScoped<AppSignInService>();
		services.AddScoped<OAuthFlowService>();

		services.AddScoped<VerificationLinkSender>();
		services.AddScoped<EmailVerificationService>();
		services.AddScoped<PasswordResetLinkSender>();
		services.AddScoped<PasswordResetService>();
		services.AddScoped<UserProfileService>();
		services.AddScoped<UserRegistrationService>();
		services.AddScoped<UserSignInService>();
		services.AddScoped<TokenAuthenticator>();
		services.AddScoped<ApiKeyService>();
		services.AddScoped<AccountDeletionService>();
		return services;
	}
}
