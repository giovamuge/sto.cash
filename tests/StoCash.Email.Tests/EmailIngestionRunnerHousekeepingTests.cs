using StoCash.Domain.Mailboxes;

namespace StoCash.Email.Tests;

/// <summary>
/// What a run does besides reading mail: it leaves the context as it found it,
/// so a long batch does not grow the change tracker, and it purges the inbox
/// once, whether or not the run gets through its mail.
/// </summary>
public sealed class EmailIngestionRunnerHousekeepingTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly IngestionRunnerFixture _fixture = new();

	[Fact]
	public async Task Nothing_a_message_touched_stays_tracked_after_the_run()
	{
		var payments = new PaymentService(
			_fixture.Context,
			_fixture.Time,
			Options.Create(new PaymentOptions())
		);
		var messages = new List<EmailMessage>();
		for (var i = 0; i < 3; i++)
		{
			var payment = await payments.CreateAsync(Owner, 10m + i, "EUR");
			messages.Add(Message($"Token: {payment.Token}"));
		}

		await _fixture
			.CreateRunner(StubMailboxEmailReceiver.Returning([.. messages]))
			.RunOnceAsync();

		Assert.Empty(_fixture.Context.ChangeTracker.Entries());
	}

	[Fact]
	public async Task A_run_purges_the_expired_inbox_even_when_there_is_no_mail()
	{
		await ExpiredEntryAsync();

		await _fixture.CreateRunner(StubMailboxEmailReceiver.Returning()).RunOnceAsync();

		Assert.Empty(_fixture.Context.InboxEntries);
	}

	[Fact]
	public async Task A_run_that_breaks_halfway_has_still_purged()
	{
		await ExpiredEntryAsync();
		var runner = _fixture.CreateRunner(
			StubMailboxEmailReceiver.Throwing(new InvalidOperationException("IMAP exploded"))
		);

		await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunOnceAsync());

		Assert.Empty(_fixture.Context.InboxEntries);
	}

	private async Task ExpiredEntryAsync()
	{
		var now = _fixture.Time.GetUtcNow();
		_fixture.Context.InboxEntries.Add(
			InboxEntry.Record(
				Guid.NewGuid(),
				Owner,
				"key",
				"a@b.example",
				null,
				now.AddDays(-40),
				now.AddDays(-10)
			)
		);
		await _fixture.Context.SaveChangesAsync();
		_fixture.Context.ChangeTracker.Clear();
	}

	private static EmailMessage Message(string body) =>
		new("notifications@testbank.example", "Payment received", body, DateTimeOffset.UnixEpoch);

	public void Dispose() => _fixture.Dispose();
}
