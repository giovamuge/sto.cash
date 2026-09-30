namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// The panels everything sits on, and the small type that labels them.
///
/// `Section` names the endpoint it drives and `Card` does not — the same split
/// the web console makes, where a card is a surface outside the console and a
/// section is an operation inside it.
/// </summary>
internal static class Surfaces
{
	public static Border Card(View content, Color? background = null) =>
		new()
		{
			BackgroundColor = background ?? Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.Border,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusCard },
			Padding = 20,
			Content = content,
		};

	public static Border Section(string title, View content)
	{
		// The content carries its own padding rather than sitting inside a
		// ContentView that exists only to apply it: a layout with one child is
		// a measure and an arrange pass that draws nothing.
		content.Margin = new Thickness(16);

		var header = new Label
		{
			Text = title.ToUpperInvariant(),
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 11,
			CharacterSpacing = 0.08,
			Padding = new Thickness(16, 10),
		};

		var stack = new VerticalStackLayout
		{
			Children =
			{
				new Border
				{
					BackgroundColor = Theme.Honey,
					Stroke = Colors.Transparent,
					StrokeThickness = 0,
					Content = header,
				},
				content,
			},
		};

		return new Border
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.Border,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusSection },
			Content = stack,
		};
	}

	/// <summary>The uppercase micro-label above a value or a field.</summary>
	public static Label MicroLabel(string text) =>
		new()
		{
			Text = text.ToUpperInvariant(),
			TextColor = Theme.Ink.I600,
			FontFamily = Theme.Type.Mono,
			FontSize = 10,
			CharacterSpacing = 0.1,
		};

	public static Label Title(string text) =>
		new()
		{
			Text = text,
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.SansBold,
			FontSize = 22,
		};

	public static Label Body(string text) =>
		new()
		{
			Text = text,
			TextColor = Theme.Ink.I700,
			FontFamily = Theme.Type.Sans,
			FontSize = 14,
		};
}
