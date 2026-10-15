using StoCash.Mobile.Ui.Behaviors;

namespace StoCash.Mobile.Ui.Components;

internal static partial class Rows
{
	/// <summary>
	/// One row: optional leading view, a title with an optional subtitle, an
	/// optional trailing value, and a chevron when tapping navigates.
	/// </summary>
	public static View Row(
		string title,
		string? subtitle = null,
		View? leading = null,
		View? trailing = null,
		Action? tapped = null,
		bool chevron = true,
		Color? titleColor = null
	)
	{
		var grid = new Grid
		{
			ColumnSpacing = 12,
			Padding = new Thickness(Inset, 11),
			MinimumHeightRequest = 44,
			BackgroundColor = Theme.Role.Surface,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Auto),
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
				new ColumnDefinition(GridLength.Auto),
			],
		};

		if (leading is not null)
		{
			grid.Add(leading, 0, 0);
		}

		var text = new VerticalStackLayout
		{
			Spacing = 2,
			VerticalOptions = LayoutOptions.Center,
			Children = { Typography.Body(title, titleColor) },
		};
		if (subtitle is not null)
		{
			text.Children.Add(Typography.Subhead(subtitle));
		}
		// Without a leading view the text starts at the inset, level with the
		// hairline above it — not one empty column's spacing further in.
		if (leading is null)
		{
			grid.Add(text, 0, 0);
			Grid.SetColumnSpan((BindableObject)text, 2);
		}
		else
		{
			grid.Add(text, 1, 0);
		}

		if (trailing is not null)
		{
			trailing.VerticalOptions = LayoutOptions.Center;
			grid.Add(trailing, 2, 0);
		}

		if (tapped is not null)
		{
			if (chevron)
			{
				var mark = Typography.Title3("›");
				mark.TextColor = Theme.Role.Tertiary;
				mark.VerticalOptions = LayoutOptions.Center;
				AutomationProperties.SetIsInAccessibleTree(mark, false);
				grid.Add(mark, 3, 0);
			}

			grid.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(tapped) });
			SemanticProperties.SetDescription(
				grid,
				subtitle is null ? title : $"{title}, {subtitle}"
			);
			NativePress.Highlight(grid);
		}

		return grid;
	}
}
