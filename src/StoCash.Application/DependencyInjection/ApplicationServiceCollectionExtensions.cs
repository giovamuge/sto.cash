using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Configuration;
using StoCash.Application.Identity;
using StoCash.Application.NotificationSources;
using StoCash.Application.Payments;
using StoCash.Application.Reconciliation;

namespace StoCash.Application.DependencyInjection;

/// <summary>
/// Composition root for the Application layer: its options and its use-case
/// services. Ports declared in Abstractions/ are bound by the layer that
/// implements them, not here.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
	public static IServiceCollection AddStoCashApplication(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services
			.AddOptions<PaymentOptions>()
			.Bind(configuration.GetSection(PaymentOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<DeploymentOptions>()
			.Bind(configuration.GetSection(DeploymentOptions.SectionName))
			.ValidateOnStart();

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
		services.AddScoped<OAuthFlowService>();

		services.AddScoped<VerificationLinkSender>();
		services.AddScoped<EmailVerificationService>();
		services.AddScoped<UserRegistrationService>();
		services.AddScoped<UserSignInService>();
		services.AddScoped<TokenAuthenticator>();
		services.AddScoped<ApiKeyService>();

		services.AddScoped<PaymentService>();
		services.AddScoped<PaymentCandidateResolver>();
		services.AddScoped<ReconciliationService>();
		services.AddScoped<VerificationProbeSender>();
		services.AddScoped<NotificationSourceService>();
		services.AddScoped<NotificationSourceVerificationService>();
		services.AddScoped<NotificationSourceResolver>();
		services.AddScoped<ExtractionTemplateService>();

		return services;
	}
}
