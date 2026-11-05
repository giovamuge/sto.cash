using Microsoft.Extensions.Logging.Abstractions;

namespace StoCash.Application.Tests;

/// <summary>
/// Intercepting the confirmation Google mails to a forwarding destination.
///
/// Gmail refuses to forward anything to an address until that request has been
/// confirmed, and it sends the request to the address itself.
/// With a single shared ingest address there was no way to tell whose setup a
/// given code belonged to, which is why this step could never complete.
/// </summary>
public partial class ForwardingConfirmationServiceTests : IDisposable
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
	public async Task AbsorbsAGoogleMessageWithNeitherLinkNorCode()
	{
		var mailbox = await AddMailboxAsync();

		var handled = await _sut.TryHandleAsync(
			Confirmation("Something else entirely", "No code here."),
			mailbox.Id
		);

		Assert.True(handled);
		Assert.Null((await ReloadAsync(mailbox.Id)).ForwardingConfirmationAt);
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
