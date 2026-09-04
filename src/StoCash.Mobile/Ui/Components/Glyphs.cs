using System.Windows.Input;
using StoCash.Mobile.Ui.Behaviors;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// Single-character controls — back chevrons, close crosses. Text rather than
/// images: they scale with the type ramp, they ship no asset, and they cost
/// nothing in app size, which is a budget this app is held to.
/// </summary>
internal static class Glyphs
{
	public static Button IconButton(string glyph, ICommand command, Color? tint = null)
	{
		var button = new Button
		{
			Text = glyph,
			Command = command,
			BackgroundColor = Colors.Transparent,
			TextColor = tint ?? Theme.Ink.Default,
			BorderWidth = 0,
			CornerRadius = 0,
			Padding = 0,
			WidthRequest = 40,
			HeightRequest = 40,
			FontFamily = Theme.Type.SansBold,
			FontSize = 26,
		};

		button.Behaviors.Add(new PressFeedbackBehavior());
		return button;
	}
}
