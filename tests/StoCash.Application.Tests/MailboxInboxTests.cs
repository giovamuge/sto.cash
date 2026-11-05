using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

public sealed class MailboxInboxTests : IDisposable
{
	private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);
	private static readonly Guid Anna = Guid.NewGuid();
	private static readonly Guid Marco = Guid.NewGuid();
	private static readonly Guid AnnasMailbox = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Now);

	[Fact]
	public async Task Entries_disappear_once_they_expire()
	{
		var inbox = Inbox();
		await inbox.RecordAsync(Message("first"), AnnasMailbox, Anna, InboxEntryKind.Unreadable);

		_time.SetUtcNow(Now.AddDays(31));

		Assert.Empty((await inbox.ListAsync(Anna, AnnasMailbox)).Items);

		// Recording does not purge: in a batch that is the same delete once per
		// message. The purge is its own call, made once per run.
		await inbox.RecordAsync(Message("second"), AnnasMailbox, Anna, InboxEntryKind.Unreadable);
		Assert.Equal(2, _database.Context.InboxEntries.Count());

		await inbox.PurgeExpiredAsync();
		Assert.Single(_database.Context.InboxEntries);
	}

	[Fact]
	public async Task A_provider_body_is_wiped_after_its_own_shorter_retention()
	{
		var inbox = Inbox();
		await inbox.RecordAsync(
			Message("google"),
			AnnasMailbox,
			Anna,
			InboxEntryKind.ProviderMessage
		);

		_time.SetUtcNow(Now.AddDays(8));
		await inbox.PurgeExpiredAsync();

		_database.Context.ChangeTracker.Clear();
		var google = Assert.Single(
			_database.Context.InboxEntries,
			e => e.Kind == InboxEntryKind.ProviderMessage
		);
		Assert.Null(google.Body);
	}

	[Fact]
	public async Task An_owner_cannot_read_another_owners_mailbox_by_its_id()
	{
		var inbox = Inbox();
		await inbox.RecordAsync(Message("annas"), AnnasMailbox, Anna, InboxEntryKind.Unreadable);

		Assert.Empty((await inbox.ListAsync(Marco, AnnasMailbox)).Items);
		Assert.Single((await inbox.ListAsync(Anna, AnnasMailbox)).Items);
	}

	public void Dispose() => _database.Dispose();

	private MailboxInbox Inbox() =>
		new(
			_database.Context,
			_time,
			Options.Create(
				new IngestOptions
				{
					InboxRetention = TimeSpan.FromDays(30),
					InboxBodyRetention = TimeSpan.FromDays(7),
				}
			)
		);

	private EmailMessage Message(string body) =>
		new("forwarding-noreply@google.com", "Subject", body, _time.GetUtcNow());
}
