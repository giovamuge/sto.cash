using System.Buffers.Text;
using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Mailboxes;
using StoCash.Application.Security;
using StoCash.Domain.Mailboxes;
using StoCash.Email.Gmail;

namespace StoCash.Email.Tests;

/// <summary>
/// A directly connected Gmail inbox, read through a scripted Gmail API: only
/// mail newer than the boundary, never history, and a revoked grant stops the
/// reading instead of being retried.
/// </summary>
public sealed class GmailMailboxReceiverTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeGmailAuthorization _google = new();
	private readonly ScriptedGmail _gmail = new();
	private readonly SecretProtector _protector = new(
		Options.Create(new SecurityOptions { EncryptionKey = Convert.ToBase64String(new byte[32]) })
	);

	public void Dispose() => _database.Dispose();

	private GmailMailboxReceiver Receiver() =>
		new(
			_database.Context,
			new GmailApiClient(new HttpClient(_gmail)),
			_google,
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

	[Fact]
	public async Task Reads_only_mail_newer_than_the_grant_and_moves_the_boundary_once_processed()
	{
		var mailbox = await ConnectAsync();
		_gmail.Add("old", Now.AddMinutes(-5), "Bonifico di prima");
		_gmail.Add("new", Now.AddMinutes(5), "Bonifico ricevuto");

		var batch = await Receiver().ReceiveAsync();

		var message = Assert.Single(batch.Messages);
		Assert.Equal("Bonifico ricevuto", message.Subject);
		Assert.Equal(TestMailboxes.Addresses.AddressFor(mailbox), message.DeliveredTo);
		Assert.Contains("from:@finecobank.com", _gmail.LastQuery);

		// Read, not yet processed: the boundary has not moved.
		Assert.Equal(
			Now.ToUnixTimeMilliseconds(),
			Assert.Single(_database.Context.MailboxCredentials).WatchFrom
		);

		// Moved in the database by id, so read from there, not from the entity.
		await batch.AcknowledgeAsync(1, CancellationToken.None);
		Assert.Equal(
			Now.AddMinutes(5).ToUnixTimeMilliseconds(),
			await _database
				.Context.MailboxCredentials.AsNoTracking()
				.Select(credential => credential.WatchFrom)
				.SingleAsync()
		);
	}

	[Fact]
	public async Task A_revoked_grant_disconnects_the_mailbox_instead_of_retrying()
	{
		var mailbox = await ConnectAsync();
		_google.AccessToken = GmailAccessToken.Revoked;

		Assert.Empty((await Receiver().ReceiveAsync()).Messages);

		Assert.Equal(MailboxMethod.Forwarding, mailbox.Method);
		Assert.Equal(EmailConnectionState.Disconnected, mailbox.State);
		Assert.Equal(0, _gmail.Requests);
	}

	/// <summary>All or nothing: a match that cannot be fetched is asked for again next run.</summary>
	[Fact]
	public async Task A_match_that_cannot_be_fetched_keeps_the_boundary_where_it_was()
	{
		await ConnectAsync();
		_gmail.Add("new", Now.AddMinutes(5), "Bonifico ricevuto");
		_gmail.Add("broken", Now.AddMinutes(6), body: null);

		Assert.Empty((await Receiver().ReceiveAsync()).Messages);
		Assert.Equal(
			Now.ToUnixTimeMilliseconds(),
			Assert.Single(_database.Context.MailboxCredentials).WatchFrom
		);
	}
}
