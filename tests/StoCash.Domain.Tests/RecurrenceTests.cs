using StoCash.Domain.Schedules;

namespace StoCash.Domain.Tests;

public class RecurrenceTests
{
	[Fact]
	public void Monthly_OnThe31st_ClampsAndComesBack()
	{
		var first = new DateOnly(2026, 1, 31);

		Assert.Equal(
			new DateOnly(2026, 2, 28),
			Recurrence.DueDateOf(first, Frequency.Monthly, 1, 1)
		);
		Assert.Equal(
			new DateOnly(2026, 3, 31),
			Recurrence.DueDateOf(first, Frequency.Monthly, 1, 2)
		);
	}

	[Theory]
	[InlineData(Frequency.Weekly, 2, 3, 2026, 2, 12)]
	[InlineData(Frequency.Monthly, 3, 2, 2026, 7, 1)]
	[InlineData(Frequency.Yearly, 1, 1, 2027, 1, 1)]
	public void DueDateOf_StepsFromTheAnchor(
		Frequency frequency,
		int interval,
		int index,
		int year,
		int month,
		int day
	)
	{
		var due = Recurrence.DueDateOf(new DateOnly(2026, 1, 1), frequency, interval, index);

		Assert.Equal(new DateOnly(year, month, day), due);
	}
}
