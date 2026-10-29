using Microsoft.EntityFrameworkCore;

namespace StoCash.Application.Tests;

/// <summary>
/// Removing a bank or a forwarding mailbox takes what hangs off it and nothing
/// else: payments stay, other owners' rows stay, and a direct connection is
/// refused so its grant is revoked at Google rather than left alive.
/// </summary>
public sealed class MailboxRemovalServiceTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();
	private static readonly Guid Marco = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();

	[Fact]
	public async Task Removing_a_bank_takes_its_templates_with_it()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Anna);
		var source = await AddSourceAsync(Anna, mailbox.Id);
		_database.Context.ExtractionTemplates.Add(
			ExtractionTemplate.Create(source.Id, "Bonifico", "Importo: 10,00 EUR", Now)
		);
		await _database.Context.SaveChangesAsync();

		Assert.True(await Service().RemoveSourceAsync(Anna, source.Id));

		Assert.Empty(_database.Context.NotificationSources.AsNoTracking());
		Assert.Empty(_database.Context.ExtractionTemplates.AsNoTracking());
	}

	[Fact]
	public async Task Nobody_removes_a_bank_that_is_not_theirs()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Anna);
		var source = await AddSourceAsync(Anna, mailbox.Id);

		Assert.False(await Service().RemoveSourceAsync(Marco, source.Id));
		Assert.Single(_database.Context.NotificationSources.AsNoTracking());
	}

	[Fact]
	public async Task Removing_a_mailbox_takes_its_banks_and_inbox_and_leaves_payments()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Anna);
		await AddSourceAsync(Anna, mailbox.Id);
		_database.Context.InboxEntries.Add(
			InboxEntry.Record(mailbox.Id, Anna, "key", "a@b.example", "s", Now, Now.AddDays(30))
		);
		_database.Context.Payments.Add(
			Payment.Create(Anna, 10m, "EUR", "PAYX7K29Q4M", Now, TimeSpan.FromDays(7))
		);
		await _database.Context.SaveChangesAsync();

		Assert.Equal(MailboxRemoval.Removed, await Service().RemoveMailboxAsync(Anna, mailbox.Id));

		Assert.Empty(_database.Context.ConnectedMailboxes.AsNoTracking());
		Assert.Empty(_database.Context.NotificationSources.AsNoTracking());
		Assert.Empty(_database.Context.InboxEntries.AsNoTracking());
		Assert.Single(_database.Context.Payments.AsNoTracking());
	}

	[Fact]
	public async Task Another_owner_reads_the_mailbox_as_not_found()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Anna);

		Assert.Equal(
			MailboxRemoval.NotFound,
			await Service().RemoveMailboxAsync(Marco, mailbox.Id)
		);
		Assert.Single(_database.Context.ConnectedMailboxes.AsNoTracking());
	}

	public void Dispose() => _database.Dispose();

	private MailboxRemovalService Service() => new(_database.Context);

	private async Task<NotificationSource> AddSourceAsync(Guid owner, Guid mailboxId)
	{
		var source = NotificationSource.Create(
			owner,
			mailboxId,
			"Intesa",
			"@intesasanpaolo.com",
			FilterFormat.Gmail,
			VerificationCodeGenerator.Generate(),
			Now
		);
		_database.Context.NotificationSources.Add(source);
		await _database.Context.SaveChangesAsync();
		return source;
	}
}
