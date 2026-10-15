using StoCash.Domain.Schedules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using DatePicker = Microsoft.Maui.Controls.DatePicker;

namespace StoCash.Mobile.Views;

/// <summary>
/// When: once or repeating, and the date that goes with it — a due date a
/// one-off may have, the first payment a repeating one must have.
/// </summary>
internal sealed partial class RequestDetailsPage
{
	private static readonly Frequency?[] Frequencies =
	[
		null,
		Frequency.Weekly,
		Frequency.Monthly,
		Frequency.Yearly,
	];

	private View When()
	{
		var repeat = Rows.Choice(
			Strings.Web("request.repeatRow"),
			RepeatName(model.Repeat),
			() => _ = ChooseRepeatAsync()
		);

		if (model.Repeat is not null)
		{
			model.DueDate ??= DateTime.Today.AddDays(7);
			return Rows.Group(
				null,
				null,
				repeat,
				Rows.Row(Strings.Web("request.firstRow"), trailing: Date()),
				Rows.Choice(
					Strings.Web("request.timesRow"),
					model.Occurrences.Length > 0
						? model.Occurrences
						: Strings.Web("request.forever"),
					() => _ = AskTimesAsync()
				)
			);
		}

		var due = Rows.Toggle(
			Strings.Web("request.dueRow"),
			model.DueDate is not null,
			on =>
			{
				model.DueDate = on ? DateTime.Today.AddDays(7) : null;
				Render();
			}
		);
		return Rows.Group(
			null,
			null,
			repeat,
			due,
			model.DueDate is null ? null : Rows.Field(Date())
		);
	}

	private DatePicker Date()
	{
		var date = new DatePicker
		{
			MinimumDate = DateTime.Today,
			Date = model.DueDate ?? DateTime.Today.AddDays(7),
			TextColor = Theme.Role.Accent,
			FontFamily = Theme.Type.Sans,
			FontSize = Theme.TextSize.Body,
		};
		date.DateSelected += (_, args) => model.DueDate = args.NewDate;
		return date;
	}

	private static string RepeatName(Frequency? frequency) =>
		Strings.Web(frequency is { } f ? $"request.repeat.{f}" : "request.repeat.once");

	private async Task ChooseRepeatAsync()
	{
		var names = Frequencies.Select(RepeatName).ToArray();
		var choice = await DisplayActionSheetAsync(null, Strings.Web("common.cancel"), null, names);
		var index = Array.IndexOf(names, choice);
		if (index < 0)
		{
			return;
		}

		model.Repeat = Frequencies[index];
		Render();
	}

	private async Task AskTimesAsync()
	{
		var times = await DisplayPromptAsync(
			Strings.Web("request.timesRow"),
			Strings.Web("request.timesPrompt"),
			"OK",
			Strings.Web("common.cancel"),
			"12",
			maxLength: 3,
			keyboard: Keyboard.Numeric,
			initialValue: model.Occurrences
		);
		if (times is null)
		{
			return;
		}

		model.Occurrences = int.TryParse(times, out var count) && count > 0 ? $"{count}" : "";
		Render();
	}
}
