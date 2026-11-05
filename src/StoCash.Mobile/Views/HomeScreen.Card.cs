using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// One account as a card: what it is and whether its payments are read on
/// their own. The scan code is not drawn here — a card is an overview, and a
/// code too small to scan comfortably only crowds it; the account's page
/// shows it full size, and the Wallet pass carries it. A QR symbol in the
/// corner says it is one tap away.
/// </summary>
internal sealed partial class HomeScreen
{
	private View Card(PayoutAccountResponse item)
	{
		var kind = PayoutKinds.Of(item);
		var white = Colors.White;

		var grid = new Grid
		{
			Padding = 18,
			ColumnSpacing = 14,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
			RowDefinitions =
			[
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Star),
				new RowDefinition(GridLength.Auto),
			],
		};

		var kindLabel = Typography.Footnote(
			Strings.Web($"payoutMethods.kind.{PayoutMethodPage.Key(kind)}")
				+ (item.IsDefault ? $" · {Strings.Web("payoutMethods.default")}" : ""),
			white.WithAlpha(0.8f)
		);
		grid.Add(kindLabel, 0, 0);

		var name = Typography.Title2(item.DisplayName);
		name.TextColor = white;
		name.LineBreakMode = LineBreakMode.TailTruncation;
		// The whole IBAN, as a card shows its number: grouped by four across the
		// card's width. At subhead size an Italian IBAN fits on one line.
		var number = Typography.Subhead(
			item.Iban is { } iban
				? IbanText.Format(iban)
				: PaymentLinks.Display(PaymentLinks.For(kind, PayoutKinds.HandleOf(item) ?? "")),
			white.WithAlpha(0.9f)
		);
		number.FontFamily = Theme.Type.Mono;
		number.LineBreakMode = LineBreakMode.MiddleTruncation;
		number.Margin = new Thickness(0, 2, 0, 0);
		// Whether the account's payments are read on their own, or what is
		// left to do — not a sum: a request does not yet say which account it
		// is paid into, so no amount can honestly be put on one card. Kept in
		// with the name, at the card's foot.
		var connection = Connection(item.Id);
		var state = State(connection);
		state.Margin = new Thickness(0, 10, 0, 0);
		var identity = new VerticalStackLayout
		{
			Spacing = 2,
			VerticalOptions = LayoutOptions.Center,
			Children = { name, number, state },
		};
		identity.VerticalOptions = LayoutOptions.End;
		grid.Add(identity, 0, 2);
		Grid.SetColumnSpan((BindableObject)identity, 2);

		if (AccountQr.PayloadFor(item) is not null)
		{
			grid.Add(Symbol.Create("qrcode", white.WithAlpha(0.9f), 22, "▦"), 1, 0);
		}

		var card = new Border
		{
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 22 },
			Background = Gradient(kind),
			Content = grid,
		};
		card.GestureRecognizers.Add(
			new TapGestureRecognizer { Command = new Command(() => _ = OpenAccountAsync(item)) }
		);
		SemanticProperties.SetDescription(
			card,
			$"{item.DisplayName}, {Strings.Web($"home.connection.{connection}")}"
		);
		return NativePress.Highlight(card);
	}

	/// <summary>"on", "pending" or "off": connected, part-way, or not set up.</summary>
	private string Connection(Guid accountId) =>
		model.DetectionFor(accountId) switch
		{
			BankStatus.Waiting or BankStatus.Receiving => "on",
			BankStatus.Setup => "pending",
			_ => "off",
		};

	/// <summary>A small capsule on the card: a dot in the state's colour, and its word.</summary>
	private static View State(string connection)
	{
		var dot = new Ellipse
		{
			WidthRequest = 8,
			HeightRequest = 8,
			Fill = connection switch
			{
				"on" => Color.FromArgb("#7ed957"),
				"pending" => Theme.Honey,
				_ => Colors.White.WithAlpha(0.6f),
			},
			VerticalOptions = LayoutOptions.Center,
		};
		var label = Typography.Footnote(Strings.Web($"home.connection.{connection}"), Colors.White);
		label.FontFamily = Theme.Type.SansBold;
		return new Border
		{
			BackgroundColor = Colors.White.WithAlpha(0.16f),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 999 },
			Padding = new Thickness(10, 4),
			HorizontalOptions = LayoutOptions.Start,
			Content = new HorizontalStackLayout { Spacing = 6, Children = { dot, label } },
		};
	}
}
