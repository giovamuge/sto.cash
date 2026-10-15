using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>The card that adds an account, and each service's colours.</summary>
internal sealed partial class HomeScreen
{
	private View AddAccountCard()
	{
		var title = Typography.Headline(Strings.Web("home.addCard"));
		title.HorizontalTextAlignment = TextAlignment.Center;
		var hint = Typography.Subhead(Strings.Web("home.addCardHint"));
		hint.HorizontalTextAlignment = TextAlignment.Center;

		var card = new Border
		{
			BackgroundColor = Theme.Role.Surface,
			Stroke = Theme.Role.Separator,
			StrokeThickness = 1.5,
			StrokeDashArray = [6, 4],
			StrokeShape = new RoundRectangle { CornerRadius = 22 },
			Content = new VerticalStackLayout
			{
				Spacing = 8,
				VerticalOptions = LayoutOptions.Center,
				Children =
				{
					Symbol.Create("plus.circle.fill", Theme.Role.Accent, 34, "+"),
					title,
					hint,
				},
			},
		};
		card.GestureRecognizers.Add(
			new TapGestureRecognizer
			{
				Command = new Command(() => _ = addAccount().ShowAsync(this, null)),
			}
		);
		SemanticProperties.SetDescription(card, Strings.Web("home.addCard"));
		return NativePress.Highlight(card);
	}

	/// <summary>Each service in its own colours, deep enough for white text.</summary>
	private static LinearGradientBrush Gradient(PayoutKind kind)
	{
		var (from, to) = kind switch
		{
			PayoutKind.PayPal => ("#003087", "#0070e0"),
			PayoutKind.Revolut => ("#191c1f", "#454b52"),
			PayoutKind.Satispay => ("#d62e35", "#f26b6f"),
			_ => ("#2b1d12", "#6b5641"),
		};
		return new LinearGradientBrush(
			[new GradientStop(Color.FromArgb(from), 0), new GradientStop(Color.FromArgb(to), 1)],
			new Point(0, 0),
			new Point(1, 1)
		);
	}
}
