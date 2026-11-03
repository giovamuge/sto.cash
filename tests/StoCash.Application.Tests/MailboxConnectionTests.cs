using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// The probe proves the mailbox, not one bank: its forwarding and the marker
/// half of the filter are what every bank on it shares. A bank added once the
/// mailbox is proven needs no probe of its own.
/// </summary>
public sealed class MailboxConnectionTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeEmailSender _emailSender = new();

	[Fact]
	public async Task A_probe_back_through_the_filter_connects_the_mailbox_and_every_bank_on_it()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		await Sources()
			.CreateAsync(Owner, mailbox.Id, "Intesa", "@intesasanpaolo.com", FilterFormat.Gmail);
		var fineco = await Sources()
			.CreateAsync(Owner, mailbox.Id, "Fineco", "@fineco.it", FilterFormat.Gmail);

		await Verification().TryHandleAsync(Probe(await SendProbeAsync(mailbox.Id)), Owner);

		_database.Context.ChangeTracker.Clear();
		Assert.Equal(
			EmailConnectionState.Connected,
			(await _database.Context.ConnectedMailboxes.FindAsync(mailbox.Id))!.State
		);
		Assert.Equal(
			EmailConnectionState.Connected,
			(await _database.Context.NotificationSources.FindAsync(fineco.Id))!.State
		);
	}

	[Fact]
	public async Task A_bank_added_to_a_proven_mailbox_is_connected_without_a_probe()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		await Verification().TryHandleAsync(Probe(await SendProbeAsync(mailbox.Id)), Owner);
		_emailSender.SentMessages.Clear();

		var fineco = await Sources()
			.CreateAsync(Owner, mailbox.Id, "Fineco", "@fineco.it", FilterFormat.Gmail);

		Assert.Equal(EmailConnectionState.Connected, fineco.State);
		Assert.Null(fineco.FirstNotificationAt);
		Assert.Empty(_emailSender.SentMessages);
	}

	/// <summary>
	/// The forwarding is the mailbox's, so a mailbox with no bank on it yet
	/// can be proven; banks added later need nothing more.
	/// </summary>
	[Fact]
	public async Task A_mailbox_with_no_bank_yet_is_proven_by_its_own_probe()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);

		await Verification().TryHandleAsync(Probe(await SendProbeAsync(mailbox.Id)), Owner);

		_database.Context.ChangeTracker.Clear();
		Assert.Equal(
			EmailConnectionState.Connected,
			(await _database.Context.ConnectedMailboxes.FindAsync(mailbox.Id))!.State
		);
	}

	/// <summary>
	/// Attribution: a probe that reached one customer's address cannot prove
	/// another customer's mailbox, however its code got there.
	/// </summary>
	[Fact]
	public async Task A_probe_attributed_to_another_account_proves_nothing()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var code = await SendProbeAsync(mailbox.Id);

		await Verification().TryHandleAsync(Probe(code), Guid.NewGuid());

		_database.Context.ChangeTracker.Clear();
		Assert.Equal(
			EmailConnectionState.Pending,
			(await _database.Context.ConnectedMailboxes.FindAsync(mailbox.Id))!.State
		);
	}

	public void Dispose() => _database.Dispose();

	private async Task<string> SendProbeAsync(Guid mailboxId)
	{
		var mailbox = await TestMailboxes
			.Service(_database.Context, _time, emailSender: _emailSender)
			.SendProbeAsync(Owner, mailboxId);
		return mailbox!.VerificationCode!;
	}

	private NotificationSourceService Sources() =>
		new(
			_database.Context,
			_time,
			TestMailboxes.Service(_database.Context, _time, emailSender: _emailSender),
			Options.Create(new DeploymentOptions { Mode = DeploymentMode.Cloud })
		);

	private NotificationSourceVerificationService Verification() =>
		new(_database.Context, _time, NullLogger<NotificationSourceVerificationService>.Instance);

	private EmailMessage Probe(string code) =>
		new("stocash@example.com", $"[StoCash-Verify] {code}", "body", _time.GetUtcNow());
}
