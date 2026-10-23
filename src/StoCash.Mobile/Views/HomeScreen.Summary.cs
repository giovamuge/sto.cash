using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>The two numbers that say how things are going, and the actions used most.</summary>
internal sealed partial class HomeScreen
{
	/// <summary>To collect, and collected over thirty days, side by side; each opens its list.</summary>
	private View Summary()
	{
		var grid = new Grid
		{
			ColumnSpacing = 12,
			Padding = new Thickness(Theme.Metric.Gutter, 0),
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Star),
			],
		};
		grid.Add(
			Stat(
				Strings.Web("home.toCollect"),
				model.ToCollect,
				"home.openCount",
				() => Open(Ledger.Pending)
			),
			0,
			0
		);
		grid.Add(
			Stat(
				Strings.Web("home.collected"),
				model.Collected,
				"home.paidCount",
				() => Open(Ledger.Paid)
			),
			1,
			0
		);
		return grid;
	}

	/// <summary>
	/// Both totals in ink, at the same weight: a green zero read as good news
	/// that was not there. The line under says what the number counts.
	/// </summary>
	private static View Stat(string label, Sum sum, string countKey, Action tapped)
	{
		var amount = Typography.Title2(Money.Format(sum.Amount, sum.Currency));
		amount.FontFamily = Theme.Type.MonoBold;
		amount.TextColor = Theme.Role.Label;
		amount.LineBreakMode = LineBreakMode.TailTruncation;

		var tile = new Border
		{
			BackgroundColor = Theme.Role.Surface,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 16 },
			Padding = new Thickness(14, 12),
			Content = new VerticalStackLayout
			{
				Spacing = 4,
				Children =
				{
					Typography.Footnote(label),
					amount,
					Typography.Footnote(Strings.Web(countKey, ("count", sum.Count))),
				},
			},
		};
		tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(tapped) });
		SemanticProperties.SetDescription(
			tile,
			$"{label}, {Money.Format(sum.Amount, sum.Currency)}"
		);
		return NativePress.Highlight(tile);
	}
}
