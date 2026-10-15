using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>The three actions used most, the first one first.</summary>
internal sealed partial class HomeScreen
{
	/// <summary>
	/// The action this app exists for as a wide accent pill, the two others as
	/// round buttons beside it. Their symbols say what they do; VoiceOver reads
	/// their names (HIG: an icon-only button still has a label).
	/// </summary>
	private View Actions()
	{
		var grid = new Grid
		{
			Padding = new Thickness(Theme.Metric.Gutter, 0),
			ColumnSpacing = 12,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		grid.Add(NewRequestButton(), 0, 0);
		grid.Add(
			Round(
				"building.columns",
				"⌂",
				Strings.Web("home.actions.addAccount"),
				() => addAccount().ShowAsync(this, null)
			),
			1,
			0
		);
		grid.Add(
			Round(
				"square.and.arrow.up",
				"↗",
				Strings.Web("home.actions.shareLink"),
				ShareLinkAsync
			),
			2,
			0
		);
		return grid;
	}

	private View NewRequestButton()
	{
		var label = Typography.Headline(Strings.Web("home.actions.newRequest"), Colors.White);
		label.VerticalOptions = LayoutOptions.Center;
		var pill = new Border
		{
			HeightRequest = 56,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 28 },
			BackgroundColor = Theme.Role.Accent,
			Content = new HorizontalStackLayout
			{
				Spacing = 8,
				HorizontalOptions = LayoutOptions.Center,
				Children = { Symbol.Create("plus", Colors.White, 20, "+"), label },
			},
		};
		return Tappable(pill, Strings.Web("home.actions.newRequest"), NewRequestAsync);
	}

	private static View Round(string symbol, string glyph, string label, Func<Task> run) =>
		Tappable(
			new Border
			{
				WidthRequest = 56,
				HeightRequest = 56,
				StrokeThickness = 0,
				StrokeShape = new RoundRectangle { CornerRadius = 28 },
				BackgroundColor = Theme.Role.Fill,
				Content = Symbol.Create(symbol, Theme.Role.Label, 22, glyph),
			},
			label,
			run
		);

	private static View Tappable(View view, string label, Func<Task> run)
	{
		view.GestureRecognizers.Add(
			new TapGestureRecognizer { Command = new Command(() => _ = run()) }
		);
		SemanticProperties.SetDescription(view, label);
		AutomationProperties.SetIsInAccessibleTree(view, true);
		return NativePress.Highlight(view);
	}

	/// <summary>The link through the share sheet; set it up first if there is none yet.</summary>
	private Task ShareLinkAsync()
	{
		if (model.ProfileLink is not { } link)
		{
			Nav.SelectTab(2);
			return Task.CompletedTask;
		}

		return Share.Default.RequestAsync(new ShareTextRequest { Uri = link, Title = link });
	}
}
