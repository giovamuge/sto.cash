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
		var intesa = await Sources()
			.CreateAsync(Owner, mailbox.Id, "Intesa", "@intesasanpaolo.com", FilterFormat.Gmail);
		var fineco = await Sources()
			.CreateAsync(Owner, mailbox.Id, "Fineco", "@fineco.it", FilterFormat.Gmail);

		await Verification().TryHandleAsync(Probe(intesa.VerificationCode), Owner);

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
		var intesa = await Sources()
			.CreateAsync(Owner, mailbox.Id, "Intesa", "@intesasanpaolo.com", FilterFormat.Gmail);
		await Verification().TryHandleAsync(Probe(intesa.VerificationCode), Owner);

		var fineco = await Sources()
			.CreateAsync(Owner, mailbox.Id, "Fineco", "@fineco.it", FilterFormat.Gmail);

		Assert.Equal(EmailConnectionState.Connected, fineco.State);
		Assert.Null(fineco.FirstNotificationAt);
		Assert.Empty(_emailSender.SentMessages);
	}

	public void Dispose() => _database.Dispose();

	private NotificationSourceService Sources() =>
		new(
			_database.Context,
			_time,
			new VerificationProbeSender(_emailSender, NullLogger<VerificationProbeSender>.Instance),
			TestMailboxes.Service(_database.Context, _time),
			Options.Create(new DeploymentOptions { Mode = DeploymentMode.Cloud })
		);

	private NotificationSourceVerificationService Verification() =>
		new(_database.Context, _time, NullLogger<NotificationSourceVerificationService>.Instance);

	private EmailMessage Probe(string code) =>
		new("stocash@example.com", $"[StoCash-Verify] {code}", "body", _time.GetUtcNow());
}
