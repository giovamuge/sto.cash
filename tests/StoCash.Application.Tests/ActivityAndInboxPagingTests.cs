using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// A payment's activity and a mailbox's inbox in pages, newest first: every
/// row once, however many share a moment.
/// </summary>
public sealed class ActivityAndInboxPagingTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Noon = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Noon);
	private readonly PaymentService _payments;

	public ActivityAndInboxPagingTests() =>
		_payments = new PaymentService(
			_database.Context,
			_time,
			Options.Create(new PaymentOptions())
		);

	[Fact]
	public async Task A_payments_activity_pages_newest_first_and_only_for_its_owner()
	{
		var payment = await AddPayment(Owner);
		for (var i = 0; i < 7; i++)
		{
			var at = i < 4 ? Noon : Noon.AddMinutes(i); // four tie
			_database.Context.PaymentLinkEvents.Add(
				PaymentLinkEvent.Record(payment.Id, PaymentLinkEventKind.Opened, at)
			);
		}

		await _database.Context.SaveChangesAsync();

		var seen = await PagingWalk.AllAsync(
			3,
			async after =>
				(
					await _payments.ListActivityAsync(
						Owner,
						payment.Id,
						new PageRequest(3, null, after)
					)
				)!
		);

		Assert.Equal(7, seen.Select(item => item.Id).Distinct().Count());
		Assert.Equal(
			seen.OrderByDescending(e => e.OccurredAt).Select(e => e.OccurredAt),
			seen.Select(e => e.OccurredAt)
		);
		Assert.Null(
			await _payments.ListActivityAsync(Guid.NewGuid(), payment.Id, PageRequest.Everything)
		);
	}

	[Fact]
	public async Task An_inbox_pages_newest_first_and_without_paging_gives_the_usual_newest_entries()
	{
		var mailbox = Guid.NewGuid();
		var inbox = Inbox();
		for (var i = 0; i < 7; i++)
		{
			var received = i < 4 ? Noon : Noon.AddMinutes(i);
			await inbox.RecordAsync(
				new EmailMessage("a@bank.example", "Subject", $"body {i}", received),
				mailbox,
				Owner,
				InboxEntryKind.Unreadable
			);
		}

		var seen = await PagingWalk.AllAsync(
			3,
			after => inbox.ListAsync(Owner, mailbox, new PageRequest(3, null, after))
		);
		var unpaged = await inbox.ListAsync(Owner, mailbox, PageRequest.Everything);

		Assert.Equal(7, seen.Select(item => item.Id).Distinct().Count());
		Assert.Equal(
			seen.OrderByDescending(e => e.ReceivedAt).Select(e => e.ReceivedAt),
			seen.Select(e => e.ReceivedAt)
		);
		Assert.Equal(7, unpaged.Items.Count);
	}

	private async Task<Payment> AddPayment(Guid owner)
	{
		var payment = Payment.Create(owner, 10m, "EUR", "PAY000001", Noon, TimeSpan.FromDays(30));
		_database.Context.Payments.Add(payment);
		await _database.Context.SaveChangesAsync();
		return payment;
	}

	private MailboxInbox Inbox() =>
		new(_database.Context, _time, Options.Create(new IngestOptions()));

	public void Dispose() => _database.Dispose();
}
