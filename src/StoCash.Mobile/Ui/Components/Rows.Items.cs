using StoCash.Mobile.Ui.Behaviors;

namespace StoCash.Mobile.Ui.Components;

/// <summary>The rows that are not a plain title and subtitle.</summary>
internal static partial class Rows
{
	/// <summary>A row that is a single action: its label in the accent, or red when destructive.</summary>
	public static View Action(string title, Action tapped, bool destructive = false)
	{
		var label = Typography.Body(title, destructive ? Theme.Role.Danger : Theme.Role.Accent);
		label.HorizontalOptions = LayoutOptions.Start;
		var grid = new Grid
		{
			Padding = new Thickness(Inset, 11),
			MinimumHeightRequest = 44,
			BackgroundColor = Theme.Role.Surface,
			Children = { label },
		};
		grid.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(tapped) });
		SemanticProperties.SetDescription(grid, title);
		return NativePress.Highlight(grid);
	}

	/// <summary>A row with a switch — the one place the HIG puts a switch.</summary>
	public static View Toggle(
		string title,
		bool isOn,
		Action<bool> changed,
		string? subtitle = null
	)
	{
		var toggle = new Switch { IsToggled = isOn, OnColor = Theme.Role.Success };
		toggle.Toggled += (_, args) => changed(args.Value);
		SemanticProperties.SetDescription(toggle, title);
		return Row(title, subtitle, trailing: toggle);
	}

	/// <summary>
	/// A labelled value, as Contacts shows one: the label small above, the
	/// value at body size, the whole row copying it when tapped.
	/// </summary>
	public static View Value(string label, string value, Action? tapped = null, bool mono = false)
	{
		var text = Typography.Body(value);
		if (mono)
		{
			// Codes are read as one unit: an IBAN broken over two lines reads
			// as two numbers. At subhead size a formatted Italian IBAN fits a
			// phone's width on one line.
			text.FontFamily = Theme.Type.Mono;
			text.FontSize = Theme.TextSize.Subhead;
			text.LineBreakMode = LineBreakMode.MiddleTruncation;
		}

		var stack = new VerticalStackLayout
		{
			Spacing = 2,
			Padding = new Thickness(Inset, 10),
			MinimumHeightRequest = 44,
			BackgroundColor = Theme.Role.Surface,
			Children = { Typography.Footnote(label), text },
		};
		SemanticProperties.SetDescription(stack, $"{label}, {value}");
		if (tapped is null)
		{
			return stack;
		}

		stack.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(tapped) });
		return NativePress.Highlight(stack);
	}

	/// <summary>A small rounded symbol tile for a row's leading edge.</summary>
	public static View Icon(string glyph, Color tint)
	{
		var label = Typography.Headline(glyph, Colors.White);
		label.HorizontalOptions = LayoutOptions.Center;
		label.VerticalOptions = LayoutOptions.Center;
		var tile = new Border
		{
			BackgroundColor = tint,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 8 },
			WidthRequest = 30,
			HeightRequest = 30,
			Content = label,
			VerticalOptions = LayoutOptions.Center,
		};
		AutomationProperties.SetIsInAccessibleTree(tile, false);
		AutomationProperties.SetExcludedWithChildren(tile, true);
		return tile;
	}
}
