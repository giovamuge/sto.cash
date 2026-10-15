namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// Where the user is in a guided flow, and how much is left — the console's
/// Stepper. Behind is ticked in moss, current is honey, ahead is outlined, so
/// the length of the flow is known before starting it.
/// </summary>
internal static class Steps
{
	public static View Bar(IReadOnlyList<string> labels, int current)
	{
		var row = new Grid { ColumnSpacing = 6, Padding = new Thickness(0, 4, 0, 16) };

		for (var index = 0; index < labels.Count; index++)
		{
			row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
			if (index < labels.Count - 1)
			{
				row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
			}
		}

		for (var index = 0; index < labels.Count; index++)
		{
			var done = index < current;
			var active = index == current;

			var dot = new Border
			{
				WidthRequest = 28,
				HeightRequest = 28,
				StrokeShape = new RoundRectangle { CornerRadius = 14 },
				Stroke = Theme.Ink.Default,
				StrokeThickness = Theme.Metric.BorderThin,
				BackgroundColor =
					done ? Theme.Moss
					: active ? Theme.Honey
					: Theme.Paper.P50,
				Content = new Label
				{
					Text = done
						? "✓"
						: (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
					TextColor = done ? Theme.Paper.P50 : Theme.Ink.Default,
					FontFamily = Theme.Type.SansBold,
					FontSize = Theme.TextSize.Footnote,
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center,
				},
			};
			// "2/3 · Who": the dot's number is otherwise only visual.
			SemanticProperties.SetDescription(dot, $"{index + 1}/{labels.Count} · {labels[index]}");
			row.Add(dot, index * 2, 0);

			if (index < labels.Count - 1)
			{
				row.Add(
					new BoxView
					{
						HeightRequest = 2,
						Color = done ? Theme.Moss : Theme.Paper.P400,
						VerticalOptions = LayoutOptions.Center,
					},
					(index * 2) + 1,
					0
				);
			}
		}

		var caption = new Label
		{
			Text = labels[Math.Min(current, labels.Count - 1)],
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.SansBold,
			FontSize = Theme.TextSize.Footnote,
		};

		return new VerticalStackLayout { Spacing = 6, Children = { row, caption } };
	}
}
