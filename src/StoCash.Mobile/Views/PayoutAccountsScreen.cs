using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Where money arrives. Listed first because a payment created before one
/// exists shows its payer no IBAN and no QR — the empty state says so rather
/// than leaving the reader to find out from a payer.
/// </summary>
internal sealed class PayoutAccountsScreen(
	PayoutAccountsViewModel model,
	Func<CreatePayoutAccountSheet> sheet
) : Screen
{
	protected override string? Heading => Strings.Get(Strings.AccountsTitle);

	internal override ValueTask OnShownAsync() => new(model.RefreshAsync());

	protected override View Build()
	{
		var list = new CollectionView
		{
			ItemTemplate = new DataTemplate(Row),
			SelectionMode = SelectionMode.None,

			// The empty state is the list's, not a row above it. As a sibling
			// it rendered before the header and so above the title, which is
			// backwards: nothing on a screen belongs above its own title.
			EmptyView = Forms.Note(Strings.Get(Strings.AccountsEmpty)),
		};
		list.SetBinding(
			ItemsView.ItemsSourceProperty,
			static (PayoutAccountsViewModel vm) => vm.Accounts
		);

		var create = Buttons.Cta(
			$"{Strings.Get(Strings.AccountsNew)} →",
			new Command(async () => await Present(sheet(), model.RefreshAsync))
		);

		var layout = new Grid
		{
			BindingContext = model,
			Padding = new Thickness(Forms.Gutter, 16),
			RowSpacing = 12,
			RowDefinitions =
			[
				new RowDefinition(GridLength.Star),
				new RowDefinition(GridLength.Auto),
			],
		};

		layout.Add(list);
		layout.Add(create);
		Grid.SetRow((BindableObject)create, 1);

		return layout;
	}

	private static View Row()
	{
		var name = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.SansBold,
			FontSize = 16,
		};
		name.SetBinding(Label.TextProperty, static (PayoutAccountResponse a) => a.DisplayName);

		var detail = new Label
		{
			TextColor = Theme.Ink.I600,
			FontFamily = Theme.Type.Mono,
			FontSize = 12,
			LineBreakMode = LineBreakMode.MiddleTruncation,
		};
		detail.SetBinding(Label.TextProperty, static (PayoutAccountResponse a) => a.Iban);

		return new Border
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusControl },
			Padding = 14,
			Margin = new Thickness(0, 0, 0, 8),
			Content = new VerticalStackLayout { Spacing = 4, Children = { name, detail } },
		};
	}
}
