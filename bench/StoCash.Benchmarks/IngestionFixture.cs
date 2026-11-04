using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Mailboxes;
using StoCash.Email.Ingestion;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Benchmarks;

/// <summary>
/// The real ingestion pipeline over a database holding a chosen number of
/// tenants, each a connected mailbox with one bank on it, and a batch of
/// messages that settle one pending payment each.
///
/// Everything runs on one DbContext, the way a worker tick does: the scope
/// load tracks every mailbox and source, and each processed message adds to
/// what the next one's SaveChanges has to walk. That growth is what this is
/// built to show, so the tracker is cleared after seeding (the rows written
/// here are not what a cycle starts with) and not again.
///
/// Rebuilt per measured batch: settling a payment twice measures AlreadyPaid.
/// </summary>
internal sealed class IngestionFixture : IDisposable
{
	private const string Sender = "noreply@intesasanpaolo.com";

	private static readonly SemanticEmailParser Parser = NewParser();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(SampleNotifications.ReceivedAt);

	public IngestionFixture(int tenants, int messages)
	{
		var context = _database.Context;
		var now = _time.GetUtcNow();
		var owners = new Guid[tenants];
		var addresses = new string[tenants];

		for (var tenant = 0; tenant < tenants; tenant++)
		{
			owners[tenant] = Guid.NewGuid();
			var mailbox = TestMailboxes.Addresses.CreateMailbox(
				owners[tenant],
				$"tenant{tenant}@gmail.com",
				FilterFormat.Gmail,
				now
			);
			addresses[tenant] = TestMailboxes.Addresses.AddressFor(mailbox);

			context.ConnectedMailboxes.Add(mailbox);
			context.NotificationSources.Add(
				NotificationSource.Create(
					owners[tenant],
					mailbox.Id,
					"Intesa Sanpaolo",
					"@intesasanpaolo.com",
					FilterFormat.Manual,
					now
				)
			);
		}

		// One pending payment per tenant, and one more per message past the
		// first tenants: message i settles payment i, owned by tenant i.
		var payments = Math.Max(tenants, messages);
		var batch = new List<EmailMessage>(messages);
		for (var index = 0; index < payments; index++)
		{
			var tenant = index % tenants;
			var token = PaymentTokenGenerator.Generate();
			context.Payments.Add(
				Payment.Create(
					owners[tenant],
					42.50m,
					"EUR",
					token,
					now.AddHours(-1),
					TimeSpan.FromHours(48),
					payerName: "Mario Rossi"
				)
			);

			if (index < messages)
			{
				batch.Add(Message(token, addresses[tenant]));
			}
		}

		context.SaveChanges();
		context.ChangeTracker.Clear();

		Messages = batch;
		Resolver = new NotificationSourceResolver(
			context,
			TestMailboxes.Addresses,
			TestOptions.Deployment()
		);
		Pipeline = NewPipeline(context, Resolver, _time);
	}

	public IReadOnlyList<EmailMessage> Messages { get; }

	public NotificationSourceResolver Resolver { get; }

	public EmailIngestionPipeline Pipeline { get; }

	/// <summary>How many entities the change tracker is holding right now.</summary>
	public int Tracked => _database.Context.ChangeTracker.Entries().Count();

	private static EmailMessage Message(string token, string deliveredTo) =>
		new(
			Sender,
			"Bonifico in entrata",
			SampleNotifications.Realistic.Replace("PAYX7K29Q4M", token),
			SampleNotifications.ReceivedAt,
			deliveredTo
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

	private static EmailIngestionPipeline NewPipeline(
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

	public void Dispose() => _database.Dispose();
}
