using System.Windows.Input;
using StoCash.Mobile.Ui.Behaviors;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// The console's buttons: a pill with an ink rule, and an offset shadow that
/// does not blur. The web draws it with `box-shadow: 3px 3px 0 ember`; a MAUI
/// Shadow at Radius 0 is the same mark, so the two read as one product rather
/// than as a port.
///
/// One Button per button — no wrapper, no overlay. Everything the look needs
/// is a property the control already has, and the press comes from a behavior.
/// </summary>
internal static class Buttons
{
	private const double Height = 46;

	public static Button Cta(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Theme.Ink.Default, Theme.Paper.P100, Theme.Ember);

	/// <summary>The neutral sibling — dismiss, cancel, secondary navigation.</summary>
	public static Button Outline(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Colors.Transparent, Theme.Ink.Default, null);

	/// <summary>The affirmative row action — confirm, verify.</summary>
	public static Button Honey(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Theme.Honey, Theme.Ink.Default, null);

	public static Button Danger(string text, ICommand command, object? parameter = null) =>
		Build(text, command, parameter, Theme.Ember600, Theme.Paper.P50, null);

	private static Button Build(
		string text,
		ICommand command,
		object? parameter,
		Color background,
		Color foreground,
		Color? shadow
	)
	{
		var button = new Button
		{
			Text = text,
			Command = command,
			CommandParameter = parameter,
			BackgroundColor = background,
			TextColor = foreground,
			BorderColor = Theme.Ink.Default,
			BorderWidth = Theme.Metric.Border,
			CornerRadius = (int)Height / 2,
			HeightRequest = Height,
			Padding = new Thickness(22, 0),
			FontFamily = Theme.Type.SansBold,
			FontSize = 13,
			CharacterSpacing = 0.04,
		};

		if (shadow is not null)
		{
			button.Shadow = PressFeedbackBehavior.Relief(new Point(3, 3));
		}

		button.Behaviors.Add(new PressFeedbackBehavior());
		return button;
	}
}
