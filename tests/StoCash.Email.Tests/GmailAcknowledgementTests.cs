using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Security;
using StoCash.Domain.Mailboxes;
using StoCash.Email.Gmail;

namespace StoCash.Email.Tests;

/// <summary>
/// The Gmail boundary moves by the credential's id, not through whatever the
/// context still tracks: the worker clears its tracker between messages, and a
/// change made to a detached credential would save nothing.
/// </summary>
public sealed class GmailAcknowledgementTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly SecretProtector _protector = new(
		Options.Create(new SecurityOptions { EncryptionKey = Convert.ToBase64String(new byte[32]) })
	);
	private readonly ScriptedGmail _gmail = new();

	[Fact]
	public async Task The_boundary_moves_even_after_the_tracker_was_cleared()
	{
		var mailbox = await ConnectAsync();
		_gmail.Add("a", Now.AddMinutes(5), "Bonifico ricevuto");
		var batch = await Receiver().ReceiveAsync();

		_database.Context.ChangeTracker.Clear();
		await batch.AcknowledgeAsync(1, CancellationToken.None);

		Assert.Equal(Now.AddMinutes(5).ToUnixTimeMilliseconds(), await WatchFromAsync(mailbox));
	}

	[Fact]
	public async Task It_stops_at_the_last_message_that_was_handled()
	{
		var mailbox = await ConnectAsync();
		_gmail.Add("a", Now.AddMinutes(5), "Bonifico ricevuto");
		_gmail.Add("b", Now.AddMinutes(6), "Bonifico ricevuto");
		_gmail.Add("c", Now.AddMinutes(7), "Bonifico ricevuto");
		var batch = await Receiver().ReceiveAsync();

		_database.Context.ChangeTracker.Clear();
		await batch.AcknowledgeAsync(2, CancellationToken.None);

		Assert.Equal(Now.AddMinutes(6).ToUnixTimeMilliseconds(), await WatchFromAsync(mailbox));
	}

	[Fact]
	public async Task It_never_moves_the_boundary_back()
	{
		var mailbox = await ConnectAsync();
		_gmail.Add("a", Now.AddMinutes(5), "Bonifico ricevuto");
		var batch = await Receiver().ReceiveAsync();
		var ahead = Now.AddHours(1).ToUnixTimeMilliseconds();
		await _database
			.CreateContext()
			.MailboxCredentials.Where(credential => credential.MailboxId == mailbox.Id)
			.ExecuteUpdateAsync(set => set.SetProperty(credential => credential.WatchFrom, ahead));

		await batch.AcknowledgeAsync(1, CancellationToken.None);

		Assert.Equal(ahead, await WatchFromAsync(mailbox));
	}

	[Fact]
	public async Task Acknowledging_nothing_leaves_the_boundary_alone()
	{
		var mailbox = await ConnectAsync();
		_gmail.Add("a", Now.AddMinutes(5), "Bonifico ricevuto");
		var batch = await Receiver().ReceiveAsync();

		await batch.AcknowledgeAsync(0, CancellationToken.None);

		Assert.Equal(Now.ToUnixTimeMilliseconds(), await WatchFromAsync(mailbox));
	}

	private async Task<long> WatchFromAsync(ConnectedMailbox mailbox) =>
		await _database
			.CreateContext()
			.MailboxCredentials.Where(credential => credential.MailboxId == mailbox.Id)
			.Select(credential => credential.WatchFrom)
			.SingleAsync();

	private GmailMailboxReceiver Receiver() =>
		new(
			_database.Context,
			new GmailApiClient(new HttpClient(_gmail)),
			new FakeGmailAuthorization(),
			_protector,
			TestMailboxes.Addresses,
			new FakeTimeProvider(Now),
			NullLogger<GmailMailboxReceiver>.Instance
		);

	private async Task<ConnectedMailbox> ConnectAsync()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner, "anna@gmail.com");
		mailbox.ConnectDirect(Now);
		_database.Context.NotificationSources.Add(
			NotificationSource.Create(
				Owner,
				mailbox.Id,
				"Fineco",
				"@finecobank.com",
				FilterFormat.Gmail,
				Now,
				contentKeywords: ["bonifico"]
			)
		);
		_database.Context.MailboxCredentials.Add(
			MailboxCredential.Create(mailbox.Id, "anna@gmail.com", _protector.Protect("rt"), Now)
		);
		await _database.Context.SaveChangesAsync();
		return mailbox;
	}

	public void Dispose() => _database.Dispose();
}
