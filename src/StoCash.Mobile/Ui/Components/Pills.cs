using StoCash.Mobile.Ui.Behaviors;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// Small rounded labels and choices — the console's badges and segmented
/// pills. Status is never colour alone: every badge carries its own text.
/// </summary>
internal static class Pills
{
	public static Border Badge(string text, Color fill, Color ink) =>
		new()
		{
			BackgroundColor = fill,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusPill },
			Padding = new Thickness(8, 2),
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.Center,
			Content = new Label
			{
				Text = text.ToUpperInvariant(),
				TextColor = ink,
				FontFamily = Theme.Type.SansBold,
				FontSize = 10,
			},
		};

	/// <summary>
	/// A row of mutually exclusive choices; the chosen one is ink-filled. Wraps
	/// onto a second line rather than scrolling, so every option stays visible
	/// while the choice is made.
	/// </summary>
	public static View Choice<T>(
		IReadOnlyList<(T Value, string Label)> options,
		T selected,
		Action<T> changed
	)
	{
		var row = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
		var buttons = new List<(T Value, Button Button)>(options.Count);

		void Paint(T current)
		{
			foreach (var (value, button) in buttons)
			{
				var on = EqualityComparer<T>.Default.Equals(value, current);
				button.BackgroundColor = on ? Theme.Ink.Default : Theme.Paper.P50;
				button.TextColor = on ? Theme.Paper.P100 : Theme.Ink.Default;
			}
		}

		foreach (var (value, label) in options)
		{
			var button = new Button
			{
				Text = label,
				BorderColor = Theme.Ink.Default,
				BorderWidth = Theme.Metric.BorderThin,
				CornerRadius = 16,
				HeightRequest = 34,
				Padding = new Thickness(12, 0),
				Margin = new Thickness(0, 0, 8, 8),
				FontFamily = Theme.Type.SansBold,
				FontSize = 12,
			};
			button.Clicked += (_, _) =>
			{
				Paint(value);
				changed(value);
			};
			button.Behaviors.Add(new PressFeedbackBehavior());
			buttons.Add((value, button));
			row.Children.Add(button);
		}

		Paint(selected);
		return row;
	}
}

/// <summary>A payment's state, filled the way the console fills it.</summary>
internal static class StatusBadge
{
	public static Border For(Domain.Payments.PaymentStatus status) =>
		Pills.Badge(
			Localization.Strings.Web($"payments.statusLabel.{status}"),
			status switch
			{
				Domain.Payments.PaymentStatus.Paid => Theme.Moss,
				Domain.Payments.PaymentStatus.NeedsReview or Domain.Payments.PaymentStatus.Failed =>
					Theme.Ember600,
				Domain.Payments.PaymentStatus.Expired => Theme.Ink.Default,
				_ => Theme.Paper.P50,
			},
			status == Domain.Payments.PaymentStatus.Pending ? Theme.Ink.Default : Theme.Paper.P50
		);
}
