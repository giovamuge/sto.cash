using System.Windows.Input;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// The app's buttons, by role rather than by look. One primary action per
/// screen (HIG: one or two prominent buttons at most), the preferred choice
/// told apart by style, never by size. No borders and no drop shadows: the
/// fill says what a button is, and the press — a spring and a light haptic —
/// is the platform's own (<see cref="Behaviors.NativePress"/>).
/// </summary>
internal static class Buttons
{
	private const double Height = 50;

	/// <summary>The screen's primary action: filled with the accent.</summary>
	public static Button Cta(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Theme.Role.Accent, Colors.White);

	/// <summary>Secondary: a quiet tinted fill.</summary>
	public static Button Outline(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Theme.Role.Fill, Theme.Role.Label);

	/// <summary>A suggestion that wants a glance — honey, used sparingly.</summary>
	public static Button Honey(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Theme.Honey, Theme.Role.Label);

	/// <summary>Destructive: tinted red, so it never reads as the primary action.</summary>
	public static Button Danger(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Theme.Role.Danger.WithAlpha(0.12f), Theme.Role.Danger);

	/// <summary>Text only, in the accent: links and low-emphasis actions.</summary>
	public static Button Plain(string text, ICommand command, object? parameter = null)
	{
		var button = Build(text, command, parameter, Colors.Transparent, Theme.Role.Accent);
		button.Padding = new Thickness(0);
		button.HorizontalOptions = LayoutOptions.Start;
		button.MinimumHeightRequest = 44;
		// A text button reads as a link in a sentence: regular weight, and it
		// wraps rather than cut its own explanation off.
		button.FontFamily = Theme.Type.Sans;
		button.FontSize = Theme.TextSize.Body;
		button.LineBreakMode = LineBreakMode.WordWrap;
#if IOS
		// UIKit centres every line of a wrapped title; a link reads from the left.
		button.HandlerChanged += static (sender, _) =>
		{
			if (sender is Button { Handler.PlatformView: UIKit.UIButton native })
			{
				native.HorizontalAlignment = UIKit.UIControlContentHorizontalAlignment.Leading;
				native.TitleLabel.TextAlignment = UIKit.UITextAlignment.Left;
			}
		};
#endif
		return button;
	}

	private static Button Build(
		string text,
		ICommand command,
		object? parameter,
		Color background,
		Color foreground
	) =>
		new()
		{
			Text = text,
			Command = command,
			CommandParameter = parameter,
			BackgroundColor = background,
			TextColor = foreground,
			BorderWidth = 0,
			CornerRadius = (int)Height / 2,
			// A minimum, not a height: the label grows with Dynamic Type.
			MinimumHeightRequest = Height,
			Padding = new Thickness(20, 0),
			FontFamily = Theme.Type.SansBold,
			FontSize = Theme.TextSize.Headline,
		};
}
