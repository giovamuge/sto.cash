using StoCash.Domain.Schedules;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>How a schedule describes itself, in both screens.</summary>
internal static class ScheduleText
{
	public static string Line(ScheduleResponse schedule) =>
		string.Join(
			" · ",
			new[]
			{
				Strings.Web($"recurring.every.{schedule.Frequency}"),
				schedule.NextDueDate is { } next
					? Strings.Web("recurring.next", ("date", Money.Date(next)))
					: null,
				schedule.Status == ScheduleStatus.Active
					? null
					: Strings.Web($"recurring.status.{schedule.Status}"),
			}.Where(part => part is not null)
		);

	public static Color Color(ScheduleStatus status) =>
		status switch
		{
			ScheduleStatus.Active => Theme.Role.Success,
			ScheduleStatus.Paused => Theme.Role.Warning,
			_ => Theme.Role.Tertiary,
		};

	public static Border Badge(ScheduleStatus status) =>
		Pills.Badge(Strings.Web($"recurring.status.{status}"), Color(status));
}
