using StoCash.Domain.Schedules;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>Rent, shared subscriptions, monthly fees — every recurring request at a glance.</summary>
internal sealed class RecurringScreen(RecurringViewModel model, Func<ScheduleScreen> detail)
	: Screen
{
	private readonly VerticalStackLayout _list = new() { Spacing = 10 };

	protected override string? Heading => Strings.Web("recurring.title");

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadListAsync();
		Render();
	}

	protected override View Build() =>
		new ScrollView
		{
			Padding = new Thickness(Forms.Gutter, 12, Forms.Gutter, 32),
			Content = new VerticalStackLayout
			{
				Spacing = 16,
				Children = { Forms.Note(Strings.Web("recurring.subtitle")), _list },
			},
		};

	private void Render()
	{
		_list.Children.Clear();
		if (model.Error is { } error)
		{
			_list.Children.Add(Notices.Error(Strings.Web(error)));
		}

		if (model.Schedules.Count == 0)
		{
			_list.Children.Add(Surfaces.Card(Forms.Note(Strings.Web("recurring.empty"))));
			return;
		}

		foreach (var schedule in model.Schedules)
		{
			_list.Children.Add(
				Tiles.Build(
					null,
					$"{schedule.Description ?? schedule.PayerName ?? Strings.Web("recurring.untitled")} — {Money.Format(schedule.Amount, schedule.Currency)}",
					ScheduleText.Line(schedule),
					async () =>
					{
						var screen = detail();
						screen.ScheduleId = schedule.Id;
						await Navigation.PushAsync(Chrome.Detail(screen));
					}
				)
			);
		}
	}
}

/// <summary>How a schedule describes itself in one line, in both screens.</summary>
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
				Strings.Web($"recurring.status.{schedule.Status}"),
			}.Where(part => part is not null)
		);

	public static Border Badge(ScheduleStatus status) =>
		Pills.Badge(
			Strings.Web($"recurring.status.{status}"),
			status switch
			{
				ScheduleStatus.Active => Theme.Moss,
				ScheduleStatus.Paused => Theme.Honey,
				_ => Theme.Ink.Default,
			},
			status == ScheduleStatus.Paused ? Theme.Ink.Default : Theme.Paper.P50
		);
}
