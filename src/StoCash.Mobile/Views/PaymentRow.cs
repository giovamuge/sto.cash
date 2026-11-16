using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// One line of the ledger, the shape of a banking app's transactions: what it
/// is for and who owes it on the left, how much and where it stands on the
/// right, the state in its colour. A recurring request is a line of the same
/// shape, marked ↻, with how often and when next in place of the payer. The
/// token is the fallback title — people remember "dinner with Luca", not
/// PAYX7K29Q4M.
///
/// One Grid of plain labels; the whole line is the target and dims under the
/// finger. Built per item, so it holds nothing it does not draw.
/// </summary>
internal static class PaymentRow
{
	internal static View Build(Action<object> open)
	{
		var host = new ContentView();
		host.BindingContextChanged += (_, _) =>
		{
			host.Content = host.BindingContext switch
			{
				PaymentResponse payment => Render(payment),
				ScheduleResponse schedule => Render(schedule),
				_ => null,
			};
		};
		host.GestureRecognizers.Add(
			new TapGestureRecognizer
			{
				Command = new Command(() =>
				{
					if (host.BindingContext is { } item)
					{
						open(item);
					}
				}),
			}
		);
		return NativePress.Highlight(host);
	}

	private static View Render(PaymentResponse payment)
	{
		var payer = payment.Description is null ? null : payment.PayerName;
		var due = payment.DueDate is { } date ? Money.Date(date) : null;
		var detail = (payer, due) switch
		{
			(null, null) => string.Empty,
			(null, _) => due,
			(_, null) => payer,
			_ => $"{payer} · {due}",
		};
		if (payment.ScheduleId is not null)
		{
			detail = detail.Length == 0 ? "↻" : $"↻ {detail}";
		}

		return Line(
			payment.Description ?? payment.PayerName ?? payment.Token,
			detail,
			Money.Format(payment.Amount, payment.Currency),
			payment.Status == PaymentStatus.Paid ? Theme.Role.Success : null,
			StatusText.Of(payment.Status),
			StatusBadge.Color(payment.Status)
		);
	}

	private static View Render(ScheduleResponse schedule) =>
		Line(
			$"↻ {schedule.Description ?? schedule.PayerName ?? Strings.Web("recurring.untitled")}",
			ScheduleText.Line(schedule),
			Money.Format(schedule.Amount, schedule.Currency),
			null,
			StatusText.Of(schedule.Status),
			ScheduleText.Color(schedule.Status)
		);

	private static Grid Line(
		string title,
		string detail,
		string amount,
		Color? amountColor,
		string state,
		Color stateColor
	)
	{
		var cell = new Grid
		{
			ColumnSpacing = 12,
			RowSpacing = 3,
			Padding = new Thickness(Theme.Metric.Gutter, 14, Theme.Metric.Gutter, 0),
			BackgroundColor = Theme.Role.Background,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
			RowDefinitions =
			[
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
				new RowDefinition(new GridLength(14)),
				new RowDefinition(GridLength.Auto),
			],
		};

		var name = Typography.Headline(title);
		name.LineBreakMode = LineBreakMode.TailTruncation;
		cell.Add(name, 0, 0);
		if (detail.Length > 0)
		{
			var sub = Typography.Subhead(detail);
			sub.LineBreakMode = LineBreakMode.TailTruncation;
			cell.Add(sub, 0, 1);
		}

		var figure = Typography.Headline(amount, amountColor);
		figure.FontFamily = Theme.Type.MonoBold;
		figure.HorizontalTextAlignment = TextAlignment.End;
		cell.Add(figure, 1, 0);

		var status = Typography.Footnote(state, stateColor);
		status.FontFamily = Theme.Type.SansBold;
		status.HorizontalTextAlignment = TextAlignment.End;
		cell.Add(status, 1, 1);

		var separator = new BoxView { HeightRequest = 0.5, Color = Theme.Role.Separator };
		cell.Add(separator, 0, 3);
		Grid.SetColumnSpan(separator, 2);

		SemanticProperties.SetDescription(cell, $"{title}, {amount}, {state}");
		return cell;
	}
}
