using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Converters;

namespace StoCash.Mobile.Views;

/// <summary>
/// One ledger row, as its own template.
///
/// Split from the screen because a DataTemplate is instantiated per visible
/// item and read on its own terms: what a row contains is a different question
/// from what the list around it does.
/// </summary>
internal static class PaymentRow
{
	/// <summary>
	/// The token in mono because it is about to be typed into a bank form, the
	/// amount right-aligned beside it, and a bar down the left in the colour of
	/// the state so the list can be scanned without reading it.
	///
	/// Two rows and three columns of one grid. The token and payer sat in a
	/// nested stack until the layout guidance was applied; here that stack is
	/// worth more than one element, because a template is rebuilt for every
	/// visible cell and again on every scroll that recycles one.
	/// </summary>
	internal static View Build()
	{
		var token = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 15,
			LineBreakMode = LineBreakMode.TailTruncation,
		};
		token.SetBinding(Label.TextProperty, static (PaymentResponse p) => p.Token);

		var payer = new Label
		{
			TextColor = Theme.Ink.I600,
			FontFamily = Theme.Type.Sans,
			FontSize = 12,
			LineBreakMode = LineBreakMode.TailTruncation,
			Margin = new Thickness(0, 2, 0, 0),
		};
		payer.SetBinding(Label.TextProperty, static (PaymentResponse p) => p.PayerName);

		var amount = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 16,
			LineBreakMode = LineBreakMode.NoWrap,
			HorizontalTextAlignment = TextAlignment.End,
			VerticalTextAlignment = TextAlignment.Center,
		};
		amount.SetBinding(
			Label.TextProperty,
			static (PaymentResponse p) => p.Amount,
			converter: MoneyConverter.Instance
		);

		var status = new BoxView { WidthRequest = 4, CornerRadius = 2 };
		status.SetBinding(
			BoxView.ColorProperty,
			static (PaymentResponse p) => p.Status,
			converter: StatusColorConverter.Instance
		);

		var cell = new Grid
		{
			ColumnSpacing = 12,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Auto),
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
			RowDefinitions =
			[
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
			],
		};

		// The state bar and the amount span both text rows; the token sits
		// above the payer in the one column that stretches.
		cell.Add(status, column: 0, row: 0);
		cell.Add(token, column: 1, row: 0);
		cell.Add(payer, column: 1, row: 1);
		cell.Add(amount, column: 2, row: 0);
		Grid.SetRowSpan(status, 2);
		Grid.SetRowSpan(amount, 2);

		return new Border
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusControl },
			Padding = new Thickness(12, 14),
			Margin = new Thickness(0, 0, 0, 8),
			Content = cell,
		};
	}
}
