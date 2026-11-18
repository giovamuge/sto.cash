using StoCash.Domain.Schedules;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>How a schedule describes itself, in both screens.</summary>
internal static class ScheduleText
{
	public static string Line(ScheduleResponse schedule)
	{
		var line = Strings.Web($"recurring.every.{schedule.Frequency}");
		if (schedule.NextDueDate is { } next)
		{
			line = $"{line} · {Strings.Web("recurring.next", ("date", Money.Date(next)))}";
		}

		return schedule.Status == ScheduleStatus.Active
			? line
			: $"{line} · {StatusText.Of(schedule.Status)}";
	}

	public static Color Color(ScheduleStatus status) =>
		status switch
		{
			ScheduleStatus.Active => Theme.Role.Success,
			ScheduleStatus.Paused => Theme.Role.Warning,
			_ => Theme.Role.Tertiary,
		};

	public static Border Badge(ScheduleStatus status) =>
		Pills.Badge(StatusText.Of(status), Color(status));
}
