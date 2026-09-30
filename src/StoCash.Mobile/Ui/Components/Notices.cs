namespace StoCash.Mobile.Ui.Components;

/// <summary>The console's inline messages: done, wrong, and "worth knowing".</summary>
internal static class Notices
{
	public static Border Success(string text) =>
		Build("✓ " + text, Theme.Moss.WithAlpha(0.15f), Theme.Moss, Theme.Moss);

	public static Border Error(string text) =>
		Build(text, Theme.Ember600.WithAlpha(0.1f), Theme.Ember600, Theme.Ember600);

	public static Border Info(string text) =>
		Build(text, Theme.Paper.P200, Theme.Paper.P400, Theme.Ink.I700, bold: false);

	public static Border Alert(string text) =>
		Build(text, Theme.Ember600, Theme.Ink.Default, Theme.Paper.P50);

	private static Border Build(string text, Color fill, Color rule, Color ink, bool bold = true) =>
		new()
		{
			BackgroundColor = fill,
			Stroke = rule,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusControl },
			Padding = new Thickness(12, 10),
			Content = new Label
			{
				Text = text,
				TextColor = ink,
				FontFamily = bold ? Theme.Type.SansBold : Theme.Type.Sans,
				FontSize = 13,
			},
		};
}
