using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;

namespace StoCash.Mobile.Views;

/// <summary>
/// One request, as the console's ledger shows it: what it is for and who owes
/// it on the left, how much and where it stands on the right. The token is the
/// fallback title, not the headline — people remember "dinner with Luca", not
/// PAYX7K29Q4M.
/// </summary>
internal static class PaymentRow
{
	internal static View Build()
	{
		var host = new ContentView();
		host.BindingContextChanged += (_, _) =>
		{
			if (host.BindingContext is PaymentResponse payment)
			{
				host.Content = Render(payment);
			}
		};
		return host;
	}

	private static View Render(PaymentResponse payment)
	{
		var title = payment.Description ?? payment.PayerName ?? payment.Token;
		var detail = string.Join(
			" · ",
			new[]
			{
				payment.Description is null ? null : payment.PayerName,
				payment.DueDate is { } due ? $"→ {Money.Date(due)}" : null,
				payment.ScheduleId is null ? null : "↻",
			}.Where(part => part is not null)
		);

		var cell = new Grid
		{
			ColumnSpacing = 12,
			RowSpacing = 4,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
			RowDefinitions =
			[
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
			],
		};

		cell.Add(
			new Label
			{
				Text = title,
				TextColor = Theme.Ink.Default,
				FontFamily = Theme.Type.SansBold,
				FontSize = 15,
				LineBreakMode = LineBreakMode.TailTruncation,
			},
			0,
			0
		);
		cell.Add(
			new Label
			{
				Text = detail,
				TextColor = Theme.Ink.I600,
				FontFamily = Theme.Type.Sans,
				FontSize = 12,
				LineBreakMode = LineBreakMode.TailTruncation,
			},
			0,
			1
		);
		cell.Add(
			new Label
			{
				Text = Money.Format(payment.Amount, payment.Currency),
				TextColor = Theme.Ink.Default,
				FontFamily = Theme.Type.MonoBold,
				FontSize = 15,
				HorizontalTextAlignment = TextAlignment.End,
			},
			1,
			0
		);
		var badge = StatusBadge.For(payment.Status);
		badge.HorizontalOptions = LayoutOptions.End;
		cell.Add(badge, 1, 1);

		return new Border
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusControl },
			Padding = new Thickness(14, 12),
			Margin = new Thickness(0, 0, 0, 8),
			Content = cell,
		};
	}
}
