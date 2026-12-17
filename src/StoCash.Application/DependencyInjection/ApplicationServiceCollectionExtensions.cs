using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Codes;
using StoCash.Application.Collections;
using StoCash.Application.Configuration;
using StoCash.Application.Housekeeping;
using StoCash.Application.Identity;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Application.Payments;
using StoCash.Application.Payouts;
using StoCash.Application.Profiles;
using StoCash.Application.Reconciliation;
using StoCash.Application.Schedules;
using StoCash.Application.Security;
using StoCash.Application.Summary;
using StoCash.Application.Wallet;
using StoCash.Application.Webhooks;

namespace StoCash.Application.DependencyInjection;

/// <summary>
/// Composition root for the Application layer: its options and its use-case
/// services. Ports declared in Abstractions/ are bound by the layer that
/// implements them, not here.
/// </summary>
public static partial class ApplicationServiceCollectionExtensions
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
			.AddOptions<WalletOptions>()
			.Bind(configuration.GetSection(WalletOptions.SectionName));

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

		services.AddSingleton<CallbackUrlPolicy>();
		services.AddScoped<WebhookSecretService>();

		// A short timeout matters here: callbacks are made after the batch, one
		// after the other, and a destination that never answers costs the end
		// of the run its whole timeout. Redirects are off because a benign
		// public URL could 302 to a private address, stepping around
		// CallbackUrlPolicy.
		services.AddScoped<PaymentCallbackDelivery>();
		services
			.AddHttpClient<PaymentCallbackNotifier>(client =>
				client.Timeout = TimeSpan.FromSeconds(5)
			)
			.ConfigurePrimaryHttpMessageHandler(() =>
				new HttpClientHandler { AllowAutoRedirect = false }
			);

		services.AddScoped<PaymentService>();
		services.AddScoped<PublicPaymentService>();
		services.AddScoped<PaymentCodeService>();
		services.AddScoped<PaymentCodeCheckout>();
		services.AddScoped<OwnerSummaryService>();
		services.AddScoped<PayoutAccountService>();
		services.AddSingleton<PassSigner>();
		services.AddScoped<WalletPassService>();
		services.AddScoped<PayeeProfileService>();
		services.AddScoped<ScheduleService>();
		services.AddScoped<OccurrenceIssuer>();
		services.AddScoped<NoticeComposer>();
		services.AddScoped<NoticeDispatcher>();
		services.AddScoped<CollectionRunner>();
		services.AddScoped<HousekeepingRunner>();
		services.AddScoped<PaymentCandidateResolver>();
		services.AddScoped<ReconciliationService>();
		// The ingest domain and server key are decoded once, not per message.
		services.AddSingleton<IngestAddressFactory>();
		services.AddScoped<ConnectedMailboxService>();
		services.AddScoped<MailboxRemovalService>();
		services.AddScoped<GmailConnectionService>();
		services.AddScoped<AccountDeletionService>();
		// The key is decoded once; the protector holds nothing else.
		services.AddSingleton<SecretProtector>();
		services.AddScoped<IngestAddressBackfill>();
		services.AddScoped<ForwardingConfirmationService>();
		services.AddScoped<MailboxInbox>();
		services.AddScoped<MailboxQueries>();
		services.AddScoped<IngestionStatusService>();

		services.AddScoped<VerificationProbeSender>();
		services.AddScoped<NotificationSourceService>();
		services.AddScoped<NotificationSourceQueries>();
		services.AddScoped<AccountDetectionService>();
		services.AddScoped<MailboxVerificationService>();
		services.AddScoped<NotificationSourceResolver>();
		services.AddScoped<ExtractionTemplateService>();

		return services.AddBanking(configuration).AddPlans(configuration);
	}
}
