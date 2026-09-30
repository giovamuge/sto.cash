using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// Text fields, sized for a thumb: 52pt tall, full width, one ink rule and
/// nothing else. No card behind them — on a phone the screen *is* the card.
/// </summary>
internal static class Inputs
{
	private const double Height = 52;

	/// <summary>The same frame around any control — a date picker, a picker.</summary>
	public static Border Frame(View control) =>
		new()
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusControl },
			Padding = new Thickness(14, 0),
			HeightRequest = Height,
			Content = control,
		};

	public static Border Field(Entry entry)
	{
		var frame = new Border
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusControl },
			Padding = new Thickness(14, 0),
			HeightRequest = Height,
			Content = entry,
		};

		entry.Behaviors.Add(new FocusFeedbackBehavior(frame));
		return frame;
	}

	/// <summary>
	/// Autocorrect and autocapitalisation are off everywhere here. Both fields
	/// hold values that are exact strings, and iOS helpfully capitalising an
	/// address or appending a space after a correction turns a right answer
	/// into a rejected one with nothing on screen to explain it.
	/// </summary>
	public static Entry Entry(
		string placeholder,
		bool password = false,
		bool email = false,
		Keyboard? keyboard = null
	) =>
		new()
		{
			Placeholder = placeholder,
			PlaceholderColor = Theme.Paper.P600,
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.Sans,
			FontSize = 16,
			IsPassword = password,
			IsTextPredictionEnabled = false,
			IsSpellCheckEnabled = false,
			Keyboard = keyboard ?? (email ? Keyboard.Create(KeyboardFlags.None) : Keyboard.Default),
			BackgroundColor = Colors.Transparent,
			VerticalOptions = LayoutOptions.Center,
		};

	/// <summary>
	/// Reveals the password. A credential that cannot be read back is a
	/// credential that gets mistyped, and this one may well contain spaces.
	/// </summary>
	public static View Reveal(Entry password)
	{
		var toggle = new Button
		{
			Text = Strings.Get(Strings.CommonShow),
			BackgroundColor = Colors.Transparent,
			TextColor = Theme.Ink.I600,
			BorderWidth = 0,
			Padding = 0,
			HeightRequest = 28,
			FontFamily = Theme.Type.Mono,
			FontSize = 11,
			HorizontalOptions = LayoutOptions.End,
		};

		toggle.Clicked += (_, _) =>
		{
			password.IsPassword = !password.IsPassword;
			toggle.Text = Strings.Get(
				password.IsPassword ? Strings.CommonShow : Strings.CommonHide
			);
		};

		return toggle;
	}
}
