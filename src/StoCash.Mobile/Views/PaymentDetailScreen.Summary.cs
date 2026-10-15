using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>The amount, who owes it, and where it stands.</summary>
internal sealed partial class PaymentDetailScreen
{
	/// <summary>The amount first, as large as the page allows; who and where it stands under it.</summary>
	/// <summary>
	/// The amount as large as the page allows, in green once it is in; who
	/// owes it under it; then where it stands as a sentence rather than a
	/// pill — the state in its colour, and when it changes or changed.
	/// </summary>
	private static View Summary(PaymentResponse payment, string amount)
	{
		var figure = new Label
		{
			Text = amount,
			FontFamily = Theme.Type.MonoBold,
			FontSize = Theme.TextSize.Display,
			TextColor =
				payment.Status == PaymentStatus.Paid ? Theme.Role.Success : Theme.Role.Label,
			HorizontalTextAlignment = TextAlignment.Center,
			LineBreakMode = LineBreakMode.NoWrap,
		};
		SemanticProperties.SetHeadingLevel(figure, SemanticHeadingLevel.Level1);

		var who = Typography.Callout(payment.PayerName ?? payment.Token, Theme.Role.Secondary);
		who.HorizontalTextAlignment = TextAlignment.Center;

		return new VerticalStackLayout
		{
			Spacing = 4,
			Padding = new Thickness(0, 8, 0, 0),
			Children = { figure, who, State(payment) },
		};
	}

	/// <summary>One label of three spans: "● Pending · due 8 Oct".</summary>
	private static Label State(PaymentResponse payment)
	{
		var color = StatusBadge.Color(payment.Status);
		var when = When(payment);
		var text = new FormattedString
		{
			Spans =
			{
				new Span { Text = "● ", TextColor = color },
				new Span
				{
					Text = Strings.Web($"payments.statusLabel.{payment.Status}"),
					TextColor = color,
					FontFamily = Theme.Type.SansBold,
				},
			},
		};
		if (when is not null)
		{
			text.Spans.Add(new Span { Text = $"  ·  {when}", TextColor = Theme.Role.Secondary });
		}

		return new Label
		{
			FormattedText = text,
			FontFamily = Theme.Type.Sans,
			FontSize = Theme.TextSize.Callout,
			HorizontalTextAlignment = TextAlignment.Center,
			Margin = new Thickness(0, 8, 0, 0),
		};
	}

	private static string? When(PaymentResponse payment) =>
		payment.Status switch
		{
			PaymentStatus.Paid when payment.PaidAt is { } paid =>
				$"{Strings.Web("payments.paidAt")} {Money.Date(DateOnly.FromDateTime(paid.LocalDateTime))}",
			PaymentStatus.Pending when payment.DueDate is { } due =>
				$"{Typography.Sentence(Strings.Web("collection.dueDate"))} {Money.Date(due)}",
			PaymentStatus.Pending or PaymentStatus.Expired =>
				$"{Strings.Web("payments.expires")} {Money.Date(DateOnly.FromDateTime(payment.ExpiresAt.LocalDateTime))}",
			_ => null,
		};
}
