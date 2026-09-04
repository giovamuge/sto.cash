using Microsoft.Extensions.Logging.Abstractions;

namespace StoCash.Application.Tests;

/// <summary>
/// Intercepting the code Google mails to a forwarding destination.
///
/// Gmail refuses to forward anything to an address until that code has been
/// pasted back into its settings, and it sends the code to the address itself.
/// With a single shared ingest address there was no way to tell whose setup a
/// given code belonged to, which is why this step could never complete.
/// </summary>
public class ForwardingConfirmationServiceTests : IDisposable
{
	private const string Google = "forwarding-noreply@google.com";

	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(Now);
	private readonly ForwardingConfirmationService _sut;

	public ForwardingConfirmationServiceTests() =>
		_sut = new ForwardingConfirmationService(
			_database.Context,
			_timeProvider,
			NullLogger<ForwardingConfirmationService>.Instance
		);

	private Task<ConnectedMailbox> AddMailboxAsync() =>
		TestMailboxes.AddAsync(_database.Context, Owner);

	private static EmailMessage Confirmation(string subject, string body, string from = Google) =>
		new(from, subject, body, Now);

	private async Task<ConnectedMailbox> ReloadAsync(Guid id) =>
		(await _database.Context.ConnectedMailboxes.FindAsync(id))!;

	[Fact]
	public async Task ReadsTheCodeFromTheSubjectAndTheLinkFromTheBody()
	{
		var mailbox = await AddMailboxAsync();

		var handled = await _sut.TryHandleAsync(
			Confirmation(
				"(#123456789) Gmail Forwarding Confirmation - Receive Mail from anna@gmail.com",
				"anna@gmail.com has requested to forward mail to you.\n"
					+ "https://mail-settings.google.com/mail/vf-ANGjdJ8-abc\n"
			),
			mailbox.Id
		);

		Assert.True(handled);

		var stored = await ReloadAsync(mailbox.Id);
		Assert.Equal("123456789", stored.ForwardingConfirmationCode);
		Assert.Equal(
			"https://mail-settings.google.com/mail/vf-ANGjdJ8-abc",
			stored.ForwardingConfirmationUrl
		);
		Assert.Equal(Now, stored.ForwardingConfirmationAt);
	}

	/// <summary>
	/// The subject form is the reliable one, but a body label is the fallback
	/// when a locale or a client rewrites it away.
	/// </summary>
	[Fact]
	public async Task FallsBackToTheLabelledCodeInTheBody()
	{
		var mailbox = await AddMailboxAsync();

		await _sut.TryHandleAsync(
			Confirmation(
				"Gmail Forwarding Confirmation",
				"Confirmation code: 987654321\nPlease paste it into Gmail."
			),
			mailbox.Id
		);

		Assert.Equal("987654321", (await ReloadAsync(mailbox.Id)).ForwardingConfirmationCode);
	}

	/// <summary>
	/// A bank notification must never be swallowed by this, however it is
	/// worded — the sender is the whole test.
	/// </summary>
	[Fact]
	public async Task IgnoresAMessageFromAnyoneElse()
	{
		var mailbox = await AddMailboxAsync();

		var handled = await _sut.TryHandleAsync(
			Confirmation(
				"(#123456789) Gmail Forwarding Confirmation",
				"Confirmation code: 123456789",
				from: "noreply@intesasanpaolo.com"
			),
			mailbox.Id
		);

		Assert.False(handled);
		Assert.Null((await ReloadAsync(mailbox.Id)).ForwardingConfirmationCode);
	}

	/// <summary>
	/// Absorbed either way: it is Google talking about a mailbox, never a bank
	/// talking about money, so it must not fall through to parsing.
	/// </summary>
	[Fact]
	public async Task AbsorbsAGoogleMessageWithNoRecognizableCode()
	{
		var mailbox = await AddMailboxAsync();

		var handled = await _sut.TryHandleAsync(
			Confirmation("Something else entirely", "No code here."),
			mailbox.Id
		);

		Assert.True(handled);
		Assert.Null((await ReloadAsync(mailbox.Id)).ForwardingConfirmationCode);
	}

	[Fact]
	public async Task AbsorbsAnUnattributedConfirmationWithoutStoringIt()
	{
		var mailbox = await AddMailboxAsync();

		var handled = await _sut.TryHandleAsync(
			Confirmation("(#123456789) Gmail Forwarding Confirmation", "Confirmation code: 1"),
			connectedMailboxId: null
		);

		Assert.True(handled);
		Assert.Null((await ReloadAsync(mailbox.Id)).ForwardingConfirmationCode);
	}

	public void Dispose() => _database.Dispose();
}
