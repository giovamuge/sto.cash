using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Collections;
using StoCash.Application.Payouts;
using StoCash.Application.Schedules;
using StoCash.Domain.Schedules;

namespace StoCash.Application.Tests;

/// <summary>
/// The owner's lists come back ordered by the database. Each is given dates
/// whose clocks read in the opposite order to the instants, so a sort on the
/// local time instead of the moment would put them the wrong way round.
/// </summary>
public sealed class ListOrderingTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	// 11:00Z, then 12:00Z, then 13:00Z — written with clocks reading 13:00, 12:00 and 05:00.
	private static readonly DateTimeOffset First = new(2026, 1, 1, 13, 0, 0, TimeSpan.FromHours(2));
	private static readonly DateTimeOffset Second = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
	private static readonly DateTimeOffset Third = new(2026, 1, 1, 5, 0, 0, TimeSpan.FromHours(-8));

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Second);

	[Fact]
	public async Task Mailboxes_come_oldest_first()
	{
		foreach (var (address, createdAt) in Shuffled("c@gmail.com", "a@gmail.com", "b@gmail.com"))
		{
			await TestMailboxes.AddAsync(_database.Context, Owner, address, createdAt: createdAt);
		}

		var listed = await TestMailboxes.Service(_database.Context, _time).ListAsync(Owner);

		Assert.Equal(["a@gmail.com", "b@gmail.com", "c@gmail.com"], listed.Select(m => m.Address));
	}

	[Fact]
	public async Task Payout_accounts_come_oldest_first()
	{
		foreach (var (name, createdAt) in Shuffled("c", "a", "b"))
		{
			_database.Context.PayoutAccounts.Add(
				PayoutAccount.Create(Owner, name, createdAt, new PayoutDetails(PayPalHandle: name))
			);
		}

		await _database.Context.SaveChangesAsync();
		var service = new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		);

		var listed = await service.ListAsync(Owner);

		Assert.Equal(["a", "b", "c"], listed.Select(account => account.DisplayName));
	}

	[Fact]
	public async Task Notices_come_oldest_first()
	{
		var payment = Payment.Create(Owner, 10m, "EUR", "PAYORDER1", First, TimeSpan.FromDays(1));
		_database.Context.Payments.Add(payment);
		var kinds = new[] { NoticeKind.Receipt, NoticeKind.OwnerPaid, NoticeKind.Reminder };
		foreach (var (kind, sentAt) in Shuffled(kinds))
		{
			_database.Context.PaymentNotices.Add(PaymentNotice.Record(payment.Id, kind, sentAt));
		}

		await _database.Context.SaveChangesAsync();
		var payments = new PaymentService(
			_database.Context,
			_time,
			Options.Create(new PaymentOptions())
		);

		var listed = await payments.ListNoticesAsync(Owner, payment.Id);

		Assert.Equal(
			[NoticeKind.OwnerPaid, NoticeKind.Reminder, NoticeKind.Receipt],
			listed.Select(notice => notice.Kind)
		);
	}

	[Fact]
	public async Task Schedules_come_newest_first()
	{
		var terms = new ScheduleTerms(10m, "EUR");
		foreach (var (_, createdAt) in Shuffled(1, 2, 3))
		{
			_database.Context.PaymentSchedules.Add(
				PaymentSchedule.Create(
					Owner,
					terms,
					Frequency.Monthly,
					1,
					new DateOnly(2026, 2, 1),
					3,
					createdAt
				)
			);
		}

		await _database.Context.SaveChangesAsync();
		var payments = new PaymentService(
			_database.Context,
			_time,
			Options.Create(new PaymentOptions())
		);
		var service = new ScheduleService(
			_database.Context,
			new OccurrenceIssuer(payments, TestPlans.Service(_database.Context, _time)),
			_time,
			Options.Create(new CollectionOptions())
		);

		var listed = (await service.ListAsync(Owner)).Items;

		Assert.Equal([Third, Second, First], listed.Select(schedule => schedule.CreatedAt));
	}

	/// <summary>The three values paired with First, Second and Third, in the order handed in.</summary>
	private static IEnumerable<(T Value, DateTimeOffset At)> Shuffled<T>(params T[] values) =>
		values.Zip(new[] { Third, First, Second }.Take(values.Length));

	public void Dispose() => _database.Dispose();
}
