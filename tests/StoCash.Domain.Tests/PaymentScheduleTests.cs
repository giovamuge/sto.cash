using StoCash.Domain.Schedules;

namespace StoCash.Domain.Tests;

public class PaymentScheduleTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static PaymentSchedule Monthly(int? occurrences = null) =>
		PaymentSchedule.Create(
			Guid.NewGuid(),
			new ScheduleTerms(500m, "eur", "Affitto", PayerEmail: " Luca@Example.com "),
			Frequency.Monthly,
			1,
			new DateOnly(2026, 2, 1),
			occurrences,
			Now
		);

	[Fact]
	public void Create_NormalizesTheTerms()
	{
		var schedule = Monthly();

		Assert.Equal("EUR", schedule.Currency);
		Assert.Equal("luca@example.com", schedule.PayerEmail);
	}

	[Fact]
	public void TryTakeNext_WaitsUntilTheLeadWindow_ThenYieldsOnce()
	{
		var schedule = Monthly();

		Assert.False(schedule.TryTakeNext(new DateOnly(2026, 1, 20), 5, out _));
		Assert.True(schedule.TryTakeNext(new DateOnly(2026, 1, 27), 5, out var due));
		Assert.Equal(new DateOnly(2026, 2, 1), due);
		Assert.False(schedule.TryTakeNext(new DateOnly(2026, 1, 27), 5, out _));
	}

	[Fact]
	public void TryTakeNext_EndsAfterTheLastOccurrence()
	{
		var schedule = Monthly(occurrences: 2);
		var farFuture = new DateOnly(2030, 1, 1);

		Assert.True(schedule.TryTakeNext(farFuture, 5, out _));
		Assert.True(schedule.TryTakeNext(farFuture, 5, out _));
		Assert.False(schedule.TryTakeNext(farFuture, 5, out _));
		Assert.Equal(ScheduleStatus.Ended, schedule.Status);
	}

	[Fact]
	public void Resume_SkipsWhatFellDueWhilePaused()
	{
		var schedule = Monthly();
		schedule.Pause();

		Assert.False(schedule.TryTakeNext(new DateOnly(2026, 6, 1), 5, out _));

		schedule.Resume(new DateOnly(2026, 5, 15));

		Assert.Equal(new DateOnly(2026, 6, 1), schedule.NextDueDate);
	}

	[Fact]
	public void Create_RefusesANonPositiveAmount()
	{
		Assert.ThrowsAny<ArgumentException>(() =>
			PaymentSchedule.Create(
				Guid.NewGuid(),
				new ScheduleTerms(0m, "EUR"),
				Frequency.Monthly,
				1,
				new DateOnly(2026, 2, 1),
				null,
				Now
			)
		);
	}
}
