using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// A payout method's mark, as the console draws it: a lettermark on the
/// service's own colour, or a bank glyph on ink. Recognisable at a glance in a
/// list of four, without shipping anyone's logo.
/// </summary>
internal static class Marks
{
	private const string BankGlyph =
		"M3 10 12 4 21 10 M5 10 5 18 M9.5 10 9.5 18 M14.5 10 14.5 18 M19 10 19 18 M3 20 21 20";

	public static View Method(PayoutKind kind, double size = 40)
	{
		var (fill, letter) = kind switch
		{
			PayoutKind.PayPal => (Color.FromArgb("#003087"), "P"),
			PayoutKind.Revolut => (Color.FromArgb("#191c1f"), "R"),
			PayoutKind.Satispay => (Color.FromArgb("#ef373e"), "S"),
			_ => (Theme.Ink.Default, (string?)null),
		};

		View content = letter is null
			? new Microsoft.Maui.Controls.Shapes.Path
			{
				Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(BankGlyph)!,
				Stroke = Theme.Paper.P50,
				StrokeThickness = 2.2,
				StrokeLineCap = PenLineCap.Round,
				StrokeLineJoin = PenLineJoin.Round,
				Aspect = Stretch.Uniform,
				WidthRequest = size * 0.5,
				HeightRequest = size * 0.5,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			}
			: new Label
			{
				Text = letter,
				TextColor = Colors.White,
				FontFamily = Theme.Type.SansBold,
				FontSize = size * 0.4,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			};

		// Always beside the method's name, so to VoiceOver it is decoration:
		// reading "R" or a bank glyph before "Revolut" only adds noise.
		var mark = new Border
		{
			BackgroundColor = fill,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = size / 2 },
			WidthRequest = size,
			HeightRequest = size,
			Padding = 0,
			Content = content,
			VerticalOptions = LayoutOptions.Center,
		};
		AutomationProperties.SetIsInAccessibleTree(mark, false);
		AutomationProperties.SetExcludedWithChildren(mark, true);
		return mark;
	}
}
