using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Configuration;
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
