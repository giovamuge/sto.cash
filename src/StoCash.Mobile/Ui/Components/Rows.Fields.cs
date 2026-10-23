using StoCash.Mobile.Ui.Behaviors;

namespace StoCash.Mobile.Ui.Components;

/// <summary>Rows that hold their own control, as Contacts and Calendar edit in place.</summary>
internal static partial class Rows
{
	/// <summary>A text field filling the row, its placeholder the only label it needs.</summary>
	public static View Field(View field, View? trailing = null)
	{
		var grid = new Grid
		{
			ColumnSpacing = 12,
			Padding = new Thickness(Inset, 0),
			MinimumHeightRequest = 48,
			BackgroundColor = Theme.Role.Surface,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		field.VerticalOptions = LayoutOptions.Center;
		grid.Add(field, 0, 0);
		if (trailing is not null)
		{
			trailing.VerticalOptions = LayoutOptions.Center;
			grid.Add(trailing, 1, 0);
		}

		return grid;
	}

	/// <summary>
	/// A setting and its current value, the value trailing in secondary ink;
	/// tapping it offers the choices.
	/// </summary>
	public static View Choice(string title, string value, Action tapped)
	{
		var label = Typography.Body(value, Theme.Role.Secondary);
		label.LineBreakMode = LineBreakMode.TailTruncation;
		label.MaximumWidthRequest = 200;
		return Row(title, trailing: label, tapped: tapped);
	}

	/// <summary>A tappable SF Symbol for a row's trailing edge, at least 44 pt to hit.</summary>
	public static View SymbolButton(string symbol, string description, Action tapped)
	{
		var icon = Symbol.Create(symbol, Theme.Role.Accent, 22, "+");
		var hit = new Grid
		{
			WidthRequest = 44,
			HeightRequest = 44,
			Children = { icon },
		};
		icon.HorizontalOptions = LayoutOptions.Center;
		icon.VerticalOptions = LayoutOptions.Center;
		hit.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(tapped) });
		SemanticProperties.SetDescription(hit, description);
		AutomationProperties.SetIsInAccessibleTree(hit, true);
		return NativePress.Highlight(hit);
	}
}
