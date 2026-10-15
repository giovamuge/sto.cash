namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// Inline status, next to what it describes (HIG, Feedback): a tinted strip in
/// the role color, no border. Alert is the one that must not be missed.
/// </summary>
internal static class Notices
{
	public static Border Success(string text) => Build("✓ " + text, Theme.Role.Success, 0.12f);

	public static Border Error(string text) => Build(text, Theme.Role.Danger, 0.1f);

	public static Border Info(string text) => Build(text, Theme.Role.Secondary, 0.08f);

	public static Border Alert(string text) => Build(text, Theme.Role.Danger, 0.16f);

	private static Border Build(string text, Color color, float tint) =>
		new()
		{
			BackgroundColor = color.WithAlpha(tint),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 12 },
			Padding = new Thickness(14, 12),
			Content = Typography.Subhead(
				text,
				color == Theme.Role.Secondary ? Theme.Role.Label : color
			),
		};
}
