using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>What the recurring request asks for, and how far along it is.</summary>
internal sealed partial class ScheduleScreen
{
	private static View Summary(ScheduleResponse schedule)
	{
		var figure = Typography.LargeTitle(Money.Format(schedule.Amount, schedule.Currency));
		figure.FontFamily = Theme.Type.MonoBold;
		figure.HorizontalTextAlignment = TextAlignment.Center;
		var line = Typography.Subhead(
			string.Join(
				" · ",
				new[]
				{
					Strings.Web($"recurring.every.{schedule.Frequency}"),
					schedule.PayerName,
				}.Where(part => part is not null)
			)
		);
		line.HorizontalTextAlignment = TextAlignment.Center;
		var badge = ScheduleText.Badge(schedule.Status);
		badge.HorizontalOptions = LayoutOptions.Center;
		return new VerticalStackLayout { Spacing = 6, Children = { figure, line, badge } };
	}

	private static View Plan(ScheduleResponse schedule) =>
		Rows.Group(
			Strings.Web("recurring.plan"),
			schedule.PayerEmail is { } email
				? Strings.Web("recurring.emailsTo", ("email", email))
				: Strings.Web("recurring.emailsOff"),
			Rows.Value(
				Typography.Sentence(Strings.Web("recurring.nextDue")),
				schedule.NextDueDate is { } next ? Money.Date(next) : "—"
			),
			Rows.Value(
				Typography.Sentence(Strings.Web("recurring.progress")),
				schedule.Occurrences is { } total
					? Strings.Web(
						"recurring.ofTotal",
						("done", schedule.GeneratedCount),
						("total", total)
					)
					: Strings.Web("recurring.openEnded", ("done", schedule.GeneratedCount))
			)
		);
}
