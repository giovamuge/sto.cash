using System.ComponentModel;
using StoCash.Domain.Payments;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Everything above the rows. At most one thing at a time asks for attention:
/// the payments waiting on a person, or — for a new owner — the steps to a
/// first request. The empty message lives here too rather than in the list's
/// EmptyView, which on iOS covers the header it should sit under.
/// </summary>
internal sealed partial class PaymentsScreen
{
	private readonly ContentView _attention = new();

	/// <summary>What the attention slot last drew, so an unchanged state is not rebuilt.</summary>
	private (Setup? Setup, int Review)? _drawn;
	private readonly Label _empty = Typography.Subhead(string.Empty);
	private View? _filter;
	private Action<Ledger>? _select;

	private static (Ledger Value, string Label)[] Filters() =>
		[
			(Ledger.All, Strings.Web("payments.filter.all")),
			(Ledger.Pending, Strings.Web("payments.filter.Pending")),
			(Ledger.Paid, Strings.Web("payments.filter.Paid")),
			(Ledger.Recurring, Strings.Web("recurring.title")),
		];

	private View Header()
	{
		_filter = Pills.Choice(Filters(), model.View, Show, out var select);
		_select = select;
		_empty.HorizontalTextAlignment = TextAlignment.Center;
		_empty.Margin = new Thickness(0, 32, 0, 0);
		model.PropertyChanged += Redraw;
		Redraw(null, new PropertyChangedEventArgs(null));

		return new VerticalStackLayout
		{
			Spacing = 16,
			Padding = new Thickness(Theme.Metric.Gutter, 8, Theme.Metric.Gutter, 8),
			Children = { _attention, _filter, _empty },
		};
	}

	private void Show(Ledger view) => model.ShowCommand.Execute(view);

	/// <summary>Opened from elsewhere on a given filter, e.g. the home screen's "See all".</summary>
	internal PaymentsScreen Showing(Ledger view)
	{
		model.View = view;
		_select?.Invoke(view);
		return this;
	}

	private void Redraw(object? sender, PropertyChangedEventArgs args)
	{
		if (
			args.PropertyName
			is not (null or nameof(model.Setup) or nameof(model.ReviewCount) or nameof(model.Items))
		)
		{
			return;
		}

		var setup = model.Setup;
		var state = (setup, model.ReviewCount);
		if (_drawn != state)
		{
			// Rebuilt only when what it says changed: the screen re-reads on
			// every visit, and a slot rebuilt each time made the list jump.
			_drawn = state;
			_attention.Content =
				setup is not null ? Checklist(setup)
				: model.HasReview ? Review()
				: null;
			_attention.IsVisible = _attention.Content is not null;
		}

		_filter!.IsVisible = setup is null;
		_empty.IsVisible = setup is null && model.Items.Count == 0;
		_empty.Text = Strings.Web(
			model.View switch
			{
				Ledger.All => "payments.empty",
				Ledger.Recurring => "recurring.empty",
				_ => "payments.emptyFilter",
			}
		);
	}

	/// <summary>The one number an owner must not miss: tapping it shows exactly those payments.</summary>
	private View Review()
	{
		var row = Rows.Row(
			model.ReviewBanner,
			Strings.Web("payments.reviewHint"),
			leading: Rows.Icon("!", Theme.Role.Danger),
			tapped: () =>
			{
				_select?.Invoke(Ledger.Review);
				Show(Ledger.Review);
			},
			titleColor: Theme.Role.Danger
		);
		row.BackgroundColor = Theme.Role.Danger.WithAlpha(0.1f);
		return new Border
		{
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			Content = row,
		};
	}

	/// <summary>The system spinner at the end of the list while a page loads.</summary>
	private static ActivityIndicator More()
	{
		var spinner = new ActivityIndicator
		{
			Color = Theme.Role.Secondary,
			Margin = new Thickness(0, 16),
			HorizontalOptions = LayoutOptions.Center,
		};
		spinner.SetBinding(
			ActivityIndicator.IsRunningProperty,
			static (PaymentsViewModel vm) => vm.LoadingMore
		);
		spinner.SetBinding(
			VisualElement.IsVisibleProperty,
			static (PaymentsViewModel vm) => vm.LoadingMore
		);
		return spinner;
	}
}
