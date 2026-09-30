namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// A large tappable card — a method to add, a bank to connect, a mailbox to
/// reuse. Honey when chosen, like the console's picked tiles.
/// </summary>
internal static class Tiles
{
	public static Border Build(
		View? mark,
		string title,
		string? subtitle,
		Action tapped,
		bool selected = false
	)
	{
		var text = new VerticalStackLayout
		{
			Spacing = 2,
			VerticalOptions = LayoutOptions.Center,
			Children =
			{
				new Label
				{
					Text = title,
					TextColor = Theme.Ink.Default,
					FontFamily = Theme.Type.SansBold,
					FontSize = 14,
				},
			},
		};

		if (subtitle is not null)
		{
			text.Children.Add(
				new Label
				{
					Text = subtitle,
					TextColor = Theme.Ink.I700,
					FontFamily = Theme.Type.Sans,
					FontSize = 12,
				}
			);
		}

		var row = new Grid
		{
			ColumnSpacing = 12,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Auto),
				new ColumnDefinition(GridLength.Star),
			],
		};
		if (mark is not null)
		{
			row.Add(mark, 0, 0);
		}
		row.Add(text, mark is null ? 0 : 1, 0);
		if (mark is null)
		{
			Grid.SetColumnSpan(text, 2);
		}

		var tile = new Border
		{
			BackgroundColor = selected ? Theme.Honey : Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			Padding = new Thickness(12, 12),
			Content = row,
		};
		tile.GestureRecognizers.Add(
			new TapGestureRecognizer
			{
				Command = new Command(() =>
				{
					try
					{
						HapticFeedback.Default.Perform(HapticFeedbackType.Click);
					}
					catch (FeatureNotSupportedException)
					{
						// No haptics; the tap still counts.
					}
					tapped();
				}),
			}
		);
		SemanticProperties.SetDescription(tile, title);
		return tile;
	}

	/// <summary>Two tiles per row, the way the console lays them out on a phone.</summary>
	public static Grid Layout(IReadOnlyList<View> tiles)
	{
		var grid = new Microsoft.Maui.Controls.Grid
		{
			ColumnSpacing = 10,
			RowSpacing = 10,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Star),
			],
		};

		for (var index = 0; index < tiles.Count; index++)
		{
			if (index % 2 == 0)
			{
				grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
			}
			grid.Add(tiles[index], index % 2, index / 2);
		}

		return grid;
	}
}
