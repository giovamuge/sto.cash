namespace StoCash.Mobile.Ui.Components;

/// <summary>Status badges and segmented choices.</summary>
internal static class Pills
{
	/// <summary>
	/// A status, in its role color on a faint tint of the same color — read at
	/// a glance, never shouting. Sentence case: capitals add noise, not meaning.
	/// </summary>
	public static Border Badge(string text, Color color) =>
		new()
		{
			BackgroundColor = color.WithAlpha(0.14f),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusPill },
			Padding = new Thickness(9, 3),
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.Center,
			Content = Typography.Caption(text, color, bold: true),
		};

	/// <summary>
	/// A segmented control (HIG: closely related choices, at most five on
	/// iPhone): a quiet track, the selected segment raised on the surface.
	/// </summary>
	public static View Choice<T>(
		IReadOnlyList<(T Value, string Label)> options,
		T selected,
		Action<T> changed
	) => Choice(options, selected, changed, out _);

	/// <param name="select">Moves the selection from code, without raising <paramref name="changed"/>.</param>
	public static View Choice<T>(
		IReadOnlyList<(T Value, string Label)> options,
		T selected,
		Action<T> changed,
		out Action<T> select
	)
	{
		var row = new Grid { ColumnSpacing = 2 };
		var buttons = new Button[options.Count];

		void Paint(T current)
		{
			for (var index = 0; index < buttons.Length; index++)
			{
				var on = EqualityComparer<T>.Default.Equals(options[index].Value, current);
				buttons[index].BackgroundColor = on ? Theme.Role.Surface : Colors.Transparent;
				buttons[index].FontFamily = on ? Theme.Type.SansBold : Theme.Type.Sans;
			}
		}

		for (var index = 0; index < options.Count; index++)
		{
			var (value, label) = options[index];
			row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
			var button = new Button
			{
				Text = label,
				TextColor = Theme.Role.Label,
				BorderWidth = 0,
				CornerRadius = 9,
				MinimumHeightRequest = 36,
				Padding = new Thickness(4, 0),
				FontSize = Theme.TextSize.Footnote,
				LineBreakMode = LineBreakMode.TailTruncation,
			};
			button.Clicked += (_, _) =>
			{
				Paint(value);
				changed(value);
			};
			buttons[index] = button;
			row.Add(button, index, 0);
		}

		Paint(selected);
		select = Paint;
		return new Border
		{
			BackgroundColor = Theme.Role.Fill,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 11 },
			Padding = 2,
			Content = row,
		};
	}
}

internal static class StatusBadge
{
	public static Border For(Domain.Payments.PaymentStatus status) =>
		Pills.Badge(Localization.Strings.Web($"payments.statusLabel.{status}"), Color(status));

	/// <summary>The one place a payment state becomes a color.</summary>
	public static Color Color(Domain.Payments.PaymentStatus status) =>
		status switch
		{
			Domain.Payments.PaymentStatus.Paid => Theme.Role.Success,
			Domain.Payments.PaymentStatus.NeedsReview or Domain.Payments.PaymentStatus.Failed =>
				Theme.Role.Danger,
			Domain.Payments.PaymentStatus.Pending => Theme.Role.Warning,
			_ => Theme.Role.Tertiary,
		};
}
