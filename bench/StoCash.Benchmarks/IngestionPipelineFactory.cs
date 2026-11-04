using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Mailboxes;
using StoCash.Email.Ingestion;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Benchmarks;

/// <summary>
/// The pipeline wired the way the composition root wires it — the semantic
/// parser the host registers as IEmailParser, not the deterministic one the
/// attribution tests use — over a context the caller owns. Logging is a no-op
/// logger.
/// </summary>
internal static class IngestionPipelineFactory
{
	/// <summary>Trained once: it is per process in production, not per batch.</summary>
	private static readonly SemanticEmailParser Parser = NewParser();

	public static EmailIngestionPipeline Create(
		StoCashDbContext context,
		NotificationSourceResolver resolver,
		TimeProvider time
	) =>
		new(
			Parser,
			new ReconciliationService(
				context,
				new PaymentCandidateResolver(
					context,
					Options.Create(
						new PaymentOptions
						{
							Expiration = TimeSpan.FromHours(48),
							FallbackMatchWindow = TimeSpan.FromHours(48),
						}
					)
				),
				TestCallbackNotifier.Unused(),
				time,
				TestOptions.Reconciliation(),
				TestOptions.Deployment()
			),
			new NotificationSourceVerificationService(
				context,
				time,
				NullLogger<NotificationSourceVerificationService>.Instance
			),
			new ForwardingConfirmationService(
				context,
				time,
				NullLogger<ForwardingConfirmationService>.Instance
			),
			resolver,
			new MailboxInbox(context, time, TestOptions.Ingest()),
			NullLogger<EmailIngestionPipeline>.Instance
		);

	private static SemanticEmailParser NewParser()
	{
		var options = TestOptions.SemanticParsing();
		return new SemanticEmailParser(
			new DeterministicEmailParser(),
			new TransactionInterpreter(options),
			options
		);
	}
}
