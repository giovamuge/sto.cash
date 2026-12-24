using Microsoft.Extensions.Options;
using StoCash.Application.Collections;
using StoCash.Application.Schedules;
using StoCash.Domain.Schedules;

namespace StoCash.Application.Tests;

/// <summary>
/// Schedules, and a schedule's instalments, in pages: every row once, in the
/// list's own order.
/// </summary>
public sealed class SchedulePagingTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Noon = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Noon);
	private readonly PaymentService _payments;
	private int _tokens;

	public SchedulePagingTests() =>
		_payments = new PaymentService(
			_database.Context,
			_time,
			Options.Create(new PaymentOptions())
		);

	[Fact]
	public async Task Schedules_page_newest_first()
	{
		var service = Schedules();
		for (var i = 0; i < 7; i++)
		{
			var at = i < 4 ? Noon : Noon.AddMinutes(i);
			_database.Context.PaymentSchedules.Add(
				PaymentSchedule.Create(
					Owner,
					new ScheduleTerms(10m, "EUR"),
					Frequency.Monthly,
					1,
					new DateOnly(2026, 6, 1),
					3,
					at
				)
			);
		}

		await _database.Context.SaveChangesAsync();

		var seen = await PagingWalk.AllAsync(
			3,
			after => service.ListAsync(Owner, new PageRequest(3, null, after))
		);

		Assert.Equal(7, seen.Select(item => item.Id).Distinct().Count());
		Assert.Equal(
			seen.OrderByDescending(s => s.CreatedAt).Select(s => s.CreatedAt),
			seen.Select(s => s.CreatedAt)
		);
	}

	[Fact]
	public async Task Instalments_page_by_due_date_newest_first_with_undated_ones_last()
	{
		var service = Schedules();
		var schedule = Guid.NewGuid();
		DateOnly?[] dues =
		[
			new DateOnly(2026, 7, 1),
			new DateOnly(2026, 7, 1),
			new DateOnly(2026, 7, 1),
			new DateOnly(2026, 8, 1),
			new DateOnly(2026, 6, 1),
			null,
			null,
		];
		foreach (var due in dues)
		{
			var payment = await AddPayment(Owner);
			payment.AttachCollection(new PaymentCollection(DueDate: due, ScheduleId: schedule));
		}

		await _database.Context.SaveChangesAsync();

		var seen = await PagingWalk.AllAsync(
			2,
			after => service.ListOccurrencesAsync(Owner, schedule, new PageRequest(2, null, after))
		);

		Assert.Equal(7, seen.Select(item => item.Id).Distinct().Count());
		Assert.Equal(dues.OrderByDescending(due => due), seen.Select(payment => payment.DueDate));
	}

	private async Task<Payment> AddPayment(Guid owner)
	{
		var payment = Payment.Create(
			owner,
			10m,
			"EUR",
			$"PAY{++_tokens:D6}",
			Noon,
			TimeSpan.FromDays(30)
		);
		_database.Context.Payments.Add(payment);
		await _database.Context.SaveChangesAsync();
		return payment;
	}

	private ScheduleService Schedules() =>
		new(
			_database.Context,
			new OccurrenceIssuer(_payments, TestPlans.Service(_database.Context, _time)),
			_time,
			Options.Create(new CollectionOptions())
		);

	public void Dispose() => _database.Dispose();
}
