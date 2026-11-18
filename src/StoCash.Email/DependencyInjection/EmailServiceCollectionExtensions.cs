using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Abstractions;
using StoCash.Email.Configuration;
using StoCash.Email.Filters;
using StoCash.Email.Gmail;
using StoCash.Email.Imap;
using StoCash.Email.Inbound;
using StoCash.Email.Ingestion;
using StoCash.Email.Parsing;
using StoCash.Email.Receiving;
using StoCash.Email.Resend;
using StoCash.Email.Smtp;

namespace StoCash.Email.DependencyInjection;

/// <summary>
/// Composition root for the Email layer: binds every Application port to its
/// concrete adapter, so no other layer names a concrete email type.
/// </summary>
public static class EmailServiceCollectionExtensions
{
	/// <summary>
	/// The configured outbound service, keyed, so a development decorator can
	/// wrap it without knowing which one it is.
	/// </summary>
	public const string DeliveryKey = "delivery";

	public static IServiceCollection AddStoCashEmail(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services
			.AddOptions<ImapReceiverOptions>()
			.Bind(configuration.GetSection(ImapReceiverOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<SmtpSenderOptions>()
			.Bind(configuration.GetSection(SmtpSenderOptions.SectionName))
			.ValidateOnStart();

		services
			.AddOptions<ResendSenderOptions>()
			.Bind(configuration.GetSection(ResendSenderOptions.SectionName))
			.Validate(
				o => !o.Enabled || (o.ApiKey.Length > 0 && o.FromAddress.Length > 0),
				"Email:Resend is enabled but ApiKey or FromAddress is missing."
			)
			.ValidateOnStart();

		// One outbound service, chosen by configuration: Resend when it is
		// enabled, SMTP otherwise.
		if (configuration.GetValue<bool>($"{ResendSenderOptions.SectionName}:Enabled"))
		{
			services
				.AddHttpClient<ResendEmailSender>()
				.ConfigureHttpClient(client =>
				{
					client.Timeout = TimeSpan.FromSeconds(30);
					client.DefaultRequestHeaders.UserAgent.ParseAdd("StoCash");
				});
			services.AddKeyedScoped<IEmailSender>(
				DeliveryKey,
				(provider, _) => provider.GetRequiredService<ResendEmailSender>()
			);
		}
		else
		{
			services.AddKeyedScoped<IEmailSender, SmtpEmailSender>(DeliveryKey);
		}
		services.AddScoped(provider => provider.GetRequiredKeyedService<IEmailSender>(DeliveryKey));
		// The interpreter trains its classifiers once at construction, so it is
		// a singleton; the parser it backs stays scoped like every other port.
		services.AddSingleton<TransactionInterpreter>();
		services.AddScoped<DeterministicEmailParser>();
		services.AddScoped<IEmailParser, SemanticEmailParser>();

		// The IMAP connection is deliberately long-lived and shared.
		services.AddSingleton<ImapConnectionManager>();
		services.AddSingleton<ImapMessageReader>();
		services.AddSingleton<IMailboxEmailReceiver, ImapEmailReceiver>();

		// Customers' own Gmail inboxes, read through the Gmail API with the
		// read-only grant they gave. Not the operational mailbox above.
		services
			.AddHttpClient<GmailApiClient>()
			.ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(30));
		services.AddScoped<IDirectMailboxReceiver, GmailMailboxReceiver>();

		// Ingestion is a job, not a resident service: nothing here starts a
		// timer or a background loop. The worker process (or, later, a push
		// endpoint) calls EmailIngestionRunner once and exits.
		services.AddScoped<EmailIngestionPipeline>();
		services.AddScoped<EmailIngestionRunner>();
		services.AddScoped<RelayedEmailReceiver>();

		services.AddSingleton<IMailFilterGenerator, GmailFilterGenerator>();
		services.AddSingleton<IMailFilterGenerator, SieveFilterGenerator>();
		services.AddSingleton<IMailFilterGenerator, ManualFilterGenerator>();
		services.AddSingleton<MailFilterGeneratorRegistry>();

		return services;
	}

	/// <summary>
	/// The development-only receiver behind the simulate endpoint, which hands
	/// a message straight to the pipeline, and — with Development:ProbeLoopback
	/// — the owner's forwarding filter played locally for the probe, so
	/// onboarding completes without the inbound tunnel. Production has no such
	/// door, so the host calls this only in Development.
	/// </summary>
	public static IServiceCollection AddStoCashDevelopmentEmail(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services.AddScoped<IEmailReceiver, TestEmailReceiver>();

		if (configuration.GetValue<bool>("Development:ProbeLoopback"))
		{
			services.AddScoped<IEmailSender, ProbeLoopbackEmailSender>();
		}

		return services;
	}
}
