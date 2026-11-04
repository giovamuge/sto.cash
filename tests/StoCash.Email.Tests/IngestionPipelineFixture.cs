using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Domain.Mailboxes;
using StoCash.Email.Inbound;
using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// A real pipeline over a throwaway database, plus the helpers every
/// attribution test needs: connect a mailbox with a source on it, then push a
/// message at it and see where it lands.
///
/// Shared so those tests read as the rule they pin rather than as forty lines
/// of wiring each.
/// </summary>
internal sealed partial class IngestionPipelineFixture : IDisposable
{
	internal const string Sender = "noreply@intesasanpaolo.com";

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);

	internal IngestionPipelineFixture(TestCallbackNotifier? callbacks = null)
	{
		Callbacks = callbacks ?? new TestCallbackNotifier();
		Payments = new PaymentService(
			_database.Context,
			_timeProvider,
			Options.Create(new PaymentOptions { Expiration = TimeSpan.FromHours(1) })
		);
	}

	internal PaymentService Payments { get; }

	internal TestCallbackNotifier Callbacks { get; }

	/// <summary>
	/// A connected mailbox with one source on it, watching the same bank every
	/// other account in these tests watches. Two customers sharing a sender
	/// pattern is the normal case, not the edge case.
	/// </summary>
	internal async Task<ConnectedMailbox> ConnectAsync(Guid owner, string address)
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, owner, address);

		_database.Context.NotificationSources.Add(
			NotificationSource.Create(
				owner,
				mailbox.Id,
				"Intesa Sanpaolo",
				"@intesasanpaolo.com",
				FilterFormat.Manual,
				_timeProvider.GetUtcNow()
			)
		);
		await _database.Context.SaveChangesAsync();

		return mailbox;
	}

	internal string IngestAddressOf(ConnectedMailbox mailbox) =>
		TestMailboxes.Addresses.AddressFor(mailbox);

	internal Task<MessageIngestionResult> ProcessAsync(
		string body,
		string? deliveredTo,
		DeploymentMode mode = DeploymentMode.Cloud
	) => ProcessMessageAsync(Sender, "Bonifico ricevuto", body, deliveredTo, mode);

	internal async Task<MessageIngestionResult> ProcessMessageAsync(
		string from,
		string? subject,
		string body,
		string? deliveredTo,
		DeploymentMode mode = DeploymentMode.Cloud
	)
	{
		var resolver = Resolver(mode);
		var message = new EmailMessage(from, subject, body, _timeProvider.GetUtcNow(), deliveredTo);

		return await Pipeline(mode, resolver)
			.ProcessAsync(message, await resolver.LoadScopeAsync());
	}

	/// <summary>A raw message pushed by the relay, attributed by its signed recipient.</summary>
	internal async Task<MessageIngestionResult> RelayAsync(string rawMime, string recipient)
	{
		var resolver = Resolver(DeploymentMode.Cloud);
		var receiver = new RelayedEmailReceiver(
			resolver,
			Pipeline(DeploymentMode.Cloud, resolver),
			new MailboxInbox(_database.Context, _timeProvider, TestOptions.Ingest()),
			Delivery,
			NullLogger<RelayedEmailReceiver>.Instance
		);

		using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(rawMime));
		return await receiver.ReceiveAsync(stream, recipient, CancellationToken.None);
	}

	internal Task SaveAsync() => _database.Context.SaveChangesAsync();

	internal async Task<ConnectedMailbox> ReloadAsync(Guid id) =>
		(await _database.Context.ConnectedMailboxes.FindAsync(id))!;

	internal async Task<PaymentStatus> StatusOf(Guid id) =>
		(await _database.Context.Payments.FindAsync(id))!.Status;

	private NotificationSourceResolver Resolver(DeploymentMode mode) =>
		new(_database.Context, TestMailboxes.Addresses, TestOptions.Deployment(mode));

	private EmailIngestionPipeline Pipeline(
		DeploymentMode mode,
		NotificationSourceResolver resolver
	)
	{
		var context = _database.Context;

		return new EmailIngestionPipeline(
			new DeterministicEmailParser(),
			new ReconciliationService(
				context,
				new PaymentCandidateResolver(context, Options.Create(new PaymentOptions())),
				TestOptions.Reconciliation(),
				TestOptions.Deployment(mode)
			),
			new NotificationSourceVerificationService(
				context,
				_timeProvider,
				NullLogger<NotificationSourceVerificationService>.Instance
			),
			new ForwardingConfirmationService(
				context,
				_timeProvider,
				NullLogger<ForwardingConfirmationService>.Instance
			),
			new MailboxInbox(context, _timeProvider, TestOptions.Ingest()),
			NullLogger<EmailIngestionPipeline>.Instance
		);
	}

	public void Dispose() => _database.Dispose();
}
