using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Converters;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The senders whose notifications get read. Registering one is what lets a
/// tokenless notification be attributed to this account at all.
/// </summary>
internal sealed class SourcesScreen(
	SourcesViewModel model,
	Func<CreateSourceSheet> sheet,
	Func<SourceDetailScreen> detail
) : Screen
{
	protected override string? Heading => Strings.Get(Strings.SourcesTitle);

	internal override ValueTask OnShownAsync() => new(model.RefreshAsync());

	protected override View Build()
	{
		var list = new CollectionView
		{
			ItemTemplate = new DataTemplate(Row),
			SelectionMode = SelectionMode.Single,

			// The empty state is the list's, not a row above it. As a sibling
			// it rendered before the header and so above the title, which is
			// backwards: nothing on a screen belongs above its own title.
			EmptyView = Forms.Note(Strings.Get(Strings.SourcesEmpty)),
		};
		list.SetBinding(ItemsView.ItemsSourceProperty, static (SourcesViewModel vm) => vm.Sources);

		// Selection is a navigation, not a state: the row is cleared straight
		// away so coming back does not show one still highlighted.
		list.SelectionChanged += async (_, args) =>
		{
			if (args.CurrentSelection.FirstOrDefault() is not NotificationSourceResponse source)
			{
				return;
			}

			list.SelectedItem = null;

			var screen = detail();
			screen.SourceId = source.Id;
			await Navigation.PushAsync(Chrome.Detail(screen));
		};

		var create = Buttons.Cta(
			$"{Strings.Get(Strings.SourcesNew)} →",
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
		name.SetBinding(Label.TextProperty, static (NotificationSourceResponse s) => s.DisplayName);

		var sender = new Label
		{
			TextColor = Theme.Ink.I600,
			FontFamily = Theme.Type.Mono,
			FontSize = 12,
		};
		sender.SetBinding(
			Label.TextProperty,
			static (NotificationSourceResponse s) => s.SenderPattern
		);

		var state = new BoxView { WidthRequest = 4, CornerRadius = 2 };
		state.SetBinding(
			BoxView.ColorProperty,
			static (NotificationSourceResponse s) => s.State,
			converter: ConnectionStateColorConverter.Instance
		);

		// The two lines of text are rows of this grid rather than a stack
		// inside one of its cells: the state bar simply spans both. A template
		// pays for its elements once per visible cell and again on recycle.
		name.Margin = new Thickness(0, 0, 0, 4);

		var columns = new Grid
		{
			ColumnSpacing = 12,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Auto),
				new ColumnDefinition(GridLength.Star),
			],
			RowDefinitions =
			[
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
			],
		};
		columns.Add(state, column: 0, row: 0);
		columns.Add(name, column: 1, row: 0);
		columns.Add(sender, column: 1, row: 1);
		Grid.SetRowSpan(state, 2);

		return new Border
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusControl },
			Padding = 14,
			Margin = new Thickness(0, 0, 0, 8),
			Content = columns,
		};
	}
}
