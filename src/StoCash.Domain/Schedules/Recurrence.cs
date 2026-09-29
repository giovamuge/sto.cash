namespace StoCash.Domain.Schedules;

/// <summary>
/// When the n-th occurrence of a schedule falls due.
///
/// Always computed from the first date, never from the previous occurrence:
/// stepping month by month from 31 January lands on 28 February and then
/// stays on the 28th for ever, while counting from the anchor gives 31 March
/// back. <see cref="DateOnly.AddMonths"/> already clamps to the month's last
/// day, which is exactly the rule people expect for "every month on the 31st".
/// </summary>
public static class Recurrence
{
	public const int MaxInterval = 12;

	public static DateOnly DueDateOf(DateOnly first, Frequency frequency, int interval, int index)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(index);
		ArgumentOutOfRangeException.ThrowIfLessThan(interval, 1);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(interval, MaxInterval);

		var steps = checked(index * interval);

		return frequency switch
		{
			Frequency.Weekly => first.AddDays(checked(steps * 7)),
			Frequency.Monthly => first.AddMonths(steps),
			Frequency.Yearly => first.AddYears(steps),
			_ => throw new ArgumentOutOfRangeException(nameof(frequency)),
		};
	}
}
