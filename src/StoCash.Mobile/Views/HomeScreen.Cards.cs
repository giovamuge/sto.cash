using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// The accounts as cards to swipe through, the next one peeking in from the
/// edge. A card says which account it is and whether its payments are read
/// on their own; tapping it opens the account, with its code full size. The
/// last card adds an account.
/// </summary>
internal sealed partial class HomeScreen
{
	private const double CardHeight = 184;

	private readonly CarouselView _cards = new()
	{
		HeightRequest = CardHeight,
		PeekAreaInsets = new Thickness(Theme.Metric.Gutter + 4, 0),
		Loop = false,
		ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Horizontal)
		{
			ItemSpacing = 10,
			SnapPointsType = SnapPointsType.MandatorySingle,
			SnapPointsAlignment = SnapPointsAlignment.Center,
		},
	};

	private readonly IndicatorView _dots = new()
	{
		IndicatorColor = Theme.Role.Separator,
		SelectedIndicatorColor = Theme.Role.Label,
		IndicatorSize = 7,
		HorizontalOptions = LayoutOptions.Center,
	};

	private IReadOnlyList<PayoutAccountResponse>? _shownAccounts;

	private View Cards()
	{
		_cards.ItemTemplate = new DataTemplate(CardHost);
		_cards.IndicatorView = _dots;
		return new VerticalStackLayout { Spacing = 10, Children = { _cards, _dots } };
	}

	/// <summary>New items only when the accounts changed, so the position holds.</summary>
	private void ShowCards()
	{
		if (_shownAccounts is { } shown && shown.SequenceEqual(model.Accounts))
		{
			return;
		}

		_shownAccounts = model.Accounts;
		_cards.ItemsSource = new List<object>([.. model.Accounts, AddCard.Instance]);
	}

	private View CardHost()
	{
		var host = new ContentView();
		host.BindingContextChanged += (_, _) =>
			host.Content = host.BindingContext switch
			{
				PayoutAccountResponse item => Card(item),
				AddCard => AddAccountCard(),
				_ => null,
			};
		return host;
	}

	/// <summary>The item standing for the last card, "add an account".</summary>
	private sealed class AddCard
	{
		internal static readonly AddCard Instance = new();
	}
}
