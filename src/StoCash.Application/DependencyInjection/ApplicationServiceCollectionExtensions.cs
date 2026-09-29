using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Collections;
using StoCash.Application.Configuration;
using StoCash.Application.Identity;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Application.Payments;
using StoCash.Application.Payouts;
using StoCash.Application.Profiles;
using StoCash.Application.Reconciliation;
using StoCash.Application.Schedules;
using StoCash.Application.Security;
using StoCash.Application.Webhooks;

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
			.AddOptions<SecurityOptions>()
			.Bind(configuration.GetSection(SecurityOptions.SectionName));

		services
			.AddOptions<CollectionOptions>()
			.Bind(configuration.GetSection(CollectionOptions.SectionName));

		services
			.AddOptions<PaymentOptions>()
			.Bind(configuration.GetSection(PaymentOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<SemanticParsingOptions>()
			.Bind(configuration.GetSection(SemanticParsingOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<ReconciliationOptions>()
			.Bind(configuration.GetSection(ReconciliationOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<DeploymentOptions>()
			.Bind(configuration.GetSection(DeploymentOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<IngestOptions>()
			.Bind(configuration.GetSection(IngestOptions.SectionName))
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

		services.AddSingleton<CallbackUrlPolicy>();
		services.AddScoped<WebhookSecretService>();

		// A short timeout matters here: a callback destination that never
		// answers would otherwise hold an ingestion cycle open. Redirects are
		// off because a benign public URL could 302 to a private address,
		// stepping around CallbackUrlPolicy.
		services
			.AddHttpClient<PaymentCallbackNotifier>(client =>
				client.Timeout = TimeSpan.FromSeconds(10)
			)
			.ConfigurePrimaryHttpMessageHandler(() =>
				new HttpClientHandler { AllowAutoRedirect = false }
			);

		services.AddScoped<PaymentService>();
		services.AddScoped<PayoutAccountService>();
		services.AddScoped<PayeeProfileService>();
		services.AddScoped<ScheduleService>();
		services.AddScoped<OccurrenceIssuer>();
		services.AddScoped<NoticeComposer>();
		services.AddScoped<NoticeDispatcher>();
		services.AddScoped<CollectionRunner>();
		services.AddScoped<PaymentCandidateResolver>();
		services.AddScoped<ReconciliationService>();
		// The ingest domain and server key are decoded once, not per message.
		services.AddSingleton<IngestAddressFactory>();
		services.AddScoped<ConnectedMailboxService>();
		services.AddScoped<DirectMailboxService>();
		// The key is decoded once; the protector holds nothing else.
		services.AddSingleton<SecretProtector>();
		services.AddScoped<IngestAddressBackfill>();
		services.AddScoped<ForwardingConfirmationService>();

		services.AddScoped<VerificationProbeSender>();
		services.AddScoped<NotificationSourceService>();
		services.AddScoped<NotificationSourceVerificationService>();
		services.AddScoped<NotificationSourceResolver>();
		services.AddScoped<ExtractionTemplateService>();

		return services;
	}
}
