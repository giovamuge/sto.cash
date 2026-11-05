using Microsoft.Extensions.Options;
using StoCash.Application.Payouts;

namespace StoCash.Application.Tests;

/// <summary>
/// Detection is turned on per account; the bank's source behind it is shared
/// by every account at that bank on the same mailbox, because the bank's mail
/// rarely says which of them the money reached.
/// </summary>
public sealed class AccountDetectionServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DetectionSender Fineco = new("FinecoBank", "@finecobank.com");

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);

	private AccountDetectionService Detection() =>
		new(
			_database.Context,
			new NotificationSourceService(
				_database.Context,
				_time,
				TestMailboxes.Service(_database.Context, _time),
				Options.Create(new DeploymentOptions())
			),
			new MailboxRemovalService(_database.Context),
			Options.Create(new DeploymentOptions())
		);

	private async Task<PayoutAccount> AddAccountAsync(string name, Guid? owner = null)
	{
		var account = PayoutAccount.Create(
			owner ?? Owner,
			name,
			_time.GetUtcNow(),
			new PayoutDetails(PayPalHandle: name)
		);
		_database.Context.PayoutAccounts.Add(account);
		await _database.Context.SaveChangesAsync();
		return account;
	}

	[Fact]
	public async Task Two_accounts_at_one_bank_share_one_source()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var first = await AddAccountAsync("Fineco 1");
		var second = await AddAccountAsync("Fineco 2");

		await Detection().EnableAsync(Owner, first.Id, mailbox.Id, Fineco);
		await Detection().EnableAsync(Owner, second.Id, mailbox.Id, Fineco);

		var source = Assert.Single(_database.Context.NotificationSources);
		Assert.Equal(source.Id, first.NotificationSourceId);
		Assert.Equal(source.Id, second.NotificationSourceId);
		Assert.Equal(FilterFormat.Gmail, source.FilterFormat);
	}

	[Fact]
	public async Task Turning_one_off_keeps_the_source_for_the_other()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var first = await AddAccountAsync("Fineco 1");
		var second = await AddAccountAsync("Fineco 2");
		await Detection().EnableAsync(Owner, first.Id, mailbox.Id, Fineco);
		await Detection().EnableAsync(Owner, second.Id, mailbox.Id, Fineco);

		Assert.True(await Detection().DisableAsync(Owner, first.Id));

		_database.Context.ChangeTracker.Clear();
		Assert.Single(_database.Context.NotificationSources);
		Assert.Null(
			(await _database.Context.PayoutAccounts.FindAsync(first.Id))!.NotificationSourceId
		);
	}

	[Fact]
	public async Task Turning_the_last_one_off_removes_the_source_and_its_templates()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var account = await AddAccountAsync("Fineco");
		await Detection().EnableAsync(Owner, account.Id, mailbox.Id, Fineco);
		_database.Context.ExtractionTemplates.Add(
			ExtractionTemplate.Create(
				account.NotificationSourceId!.Value,
				"Bonifico",
				"Importo: 10,00 EUR",
				_time.GetUtcNow()
			)
		);
		await _database.Context.SaveChangesAsync();

		await Detection().DisableAsync(Owner, account.Id);

		_database.Context.ChangeTracker.Clear();
		Assert.Empty(_database.Context.NotificationSources);
		Assert.Empty(_database.Context.ExtractionTemplates);
	}

	[Fact]
	public async Task Deleting_the_last_account_removes_its_source()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var account = await AddAccountAsync("Fineco");
		await Detection().EnableAsync(Owner, account.Id, mailbox.Id, Fineco);

		await new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		).DeleteAsync(Owner, account.Id);

		_database.Context.ChangeTracker.Clear();
		Assert.Empty(_database.Context.NotificationSources);
	}

	[Fact]
	public async Task Moving_an_account_to_another_bank_releases_the_old_source()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var account = await AddAccountAsync("Conto");
		await Detection().EnableAsync(Owner, account.Id, mailbox.Id, Fineco);

		await Detection()
			.EnableAsync(Owner, account.Id, mailbox.Id, new DetectionSender("N26", "@n26.com"));

		_database.Context.ChangeTracker.Clear();
		var source = Assert.Single(_database.Context.NotificationSources);
		Assert.Equal("@n26.com", source.SenderPattern);
	}

	/// <summary>A source registered before accounts pointed at sources is adopted, not doubled.</summary>
	[Fact]
	public async Task An_existing_source_with_that_sender_is_adopted()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var legacy = NotificationSource.Create(
			Owner,
			mailbox.Id,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Gmail,
			_time.GetUtcNow()
		);
		_database.Context.NotificationSources.Add(legacy);
		await _database.Context.SaveChangesAsync();
		var account = await AddAccountAsync("Fineco");

		await Detection().EnableAsync(Owner, account.Id, mailbox.Id, Fineco);

		Assert.Equal(legacy.Id, account.NotificationSourceId);
		Assert.Single(_database.Context.NotificationSources);
	}

	[Fact]
	public async Task Someone_elses_mailbox_is_refused()
	{
		var theirs = await TestMailboxes.AddAsync(_database.Context, Guid.NewGuid());
		var account = await AddAccountAsync("Fineco");

		await Assert.ThrowsAsync<ArgumentException>(() =>
			Detection().EnableAsync(Owner, account.Id, theirs.Id, Fineco)
		);
		Assert.Empty(_database.Context.NotificationSources);
	}

	[Fact]
	public async Task Someone_elses_account_is_not_found()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var theirs = await AddAccountAsync("Fineco", Guid.NewGuid());

		Assert.Null(await Detection().EnableAsync(Owner, theirs.Id, mailbox.Id, Fineco));
		Assert.False(await Detection().DisableAsync(Owner, theirs.Id));
	}

	public void Dispose() => _database.Dispose();
}
