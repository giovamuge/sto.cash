using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Abstractions;
using StoCash.Email.Configuration;
using StoCash.Email.Filters;
using StoCash.Email.Imap;
using StoCash.Email.Ingestion;
using StoCash.Email.Parsing;
using StoCash.Email.Receiving;
using StoCash.Email.Smtp;

namespace StoCash.Email.DependencyInjection;

/// <summary>
/// Composition root for the Email layer: binds every Application port to its
/// concrete adapter, so no other layer names a concrete email type.
/// </summary>
public static class EmailServiceCollectionExtensions
{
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

		services.AddScoped<IEmailReceiver, TestEmailReceiver>();
		services.AddScoped<IEmailSender, SmtpEmailSender>();
		services.AddScoped<IEmailParser, DeterministicEmailParser>();

		// The IMAP connection is deliberately long-lived and shared; the
		// checkpoint store is scoped because it touches the DbContext.
		services.AddSingleton<ImapConnectionManager>();
		services.AddSingleton<ImapMessageReader>();
		services.AddSingleton<IMailboxEmailReceiver, ImapEmailReceiver>();
		services.AddScoped<MailboxCheckpointStore>();

		// Ingestion is a job, not a resident service: nothing here starts a
		// timer or a background loop. The worker process (or, later, a push
		// endpoint) calls EmailIngestionRunner once and exits.
		services.AddScoped<EmailIngestionPipeline>();
		services.AddScoped<EmailIngestionRunner>();

		services.AddSingleton<IMailFilterGenerator, GmailFilterGenerator>();
		services.AddSingleton<IMailFilterGenerator, SieveFilterGenerator>();
		services.AddSingleton<IMailFilterGenerator, ManualFilterGenerator>();
		services.AddSingleton<MailFilterGeneratorRegistry>();

		return services;
	}
}
