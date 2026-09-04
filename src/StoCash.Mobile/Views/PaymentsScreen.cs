using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The ledger: filter along the top, payments in the middle, create at the
/// bottom. Tapping a row opens it.
/// </summary>
internal sealed class PaymentsScreen(
	PaymentsViewModel model,
	Func<CreatePaymentSheet> sheet,
	Func<PaymentDetailScreen> detail
) : Screen
{
	protected override string? Heading => Strings.Get(Strings.PaymentsTitle);

	/// <summary>
	/// The task is returned rather than awaited: there is nothing to do after
	/// it, so awaiting would only build a state machine to hand back the same
	/// result.
	/// </summary>
	internal override ValueTask OnShownAsync() => new(model.RefreshAsync());

	protected override View Build()
	{
		var list = BuildList();

		var refresh = new RefreshView { Content = list, RefreshColor = Theme.Ember };
		refresh.SetBinding(
			RefreshView.IsRefreshingProperty,
			static (PaymentsViewModel vm) => vm.Busy,
			mode: BindingMode.OneWay
		);
		refresh.Command = model.RefreshCommand;

		var create = Buttons.Cta(
			$"{Strings.Get(Strings.PaymentsNew)} →",
			new Command(async () => await Present(sheet(), model.RefreshAsync))
		);

		var layout = new Grid
		{
			BindingContext = model,
			Padding = new Thickness(Theme.Metric.Gutter, 12),
			RowSpacing = 12,
			// One definition per row that is actually used. A view assigned to
			// a row that was never defined is clamped into the last one, which
			// puts it on top of whatever is already there.
			RowDefinitions =
			[
				new RowDefinition(GridLength.Star),
				new RowDefinition(GridLength.Auto),
			],
		};

		layout.Add(refresh);
		layout.Add(create);
		Grid.SetRow((BindableObject)refresh, 0);
		Grid.SetRow((BindableObject)create, 1);

		return layout;
	}

	private CollectionView BuildList()
	{
		var list = new CollectionView
		{
			ItemTemplate = new DataTemplate(PaymentRow.Build),
			SelectionMode = SelectionMode.Single,

			// The filters scroll with the list rather than sitting in a fixed
			// strip above it: on iOS whatever qualifies a list leaves with the
			// large title, which the navigation bar now draws itself.
			Header = Filters(),
		};

		list.SetBinding(
			ItemsView.ItemsSourceProperty,
			static (PaymentsViewModel vm) => vm.Payments
		);

		// Selection is a navigation, not a state: the row is cleared straight
		// away so coming back does not show one still highlighted.
		list.SelectionChanged += async (_, args) =>
		{
			if (args.CurrentSelection.FirstOrDefault() is not PaymentResponse payment)
			{
				return;
			}

			list.SelectedItem = null;

			var screen = detail();
			screen.PaymentId = payment.Id;
			await Navigation.PushAsync(Chrome.Detail(screen));
		};

		return list;
	}

	/// <summary>
	/// The states worth filtering by, in the order the console lists them.
	/// Scrolls horizontally because five pills do not fit a narrow phone, and
	/// truncating the last one would hide the review queue.
	/// </summary>
	private View Filters()
	{
		var row = new HorizontalStackLayout { Spacing = 8 };

		foreach (var (label, status) in Choices())
		{
			var button = new Button
			{
				Text = label,
				BackgroundColor = Colors.Transparent,
				TextColor = Theme.Ink.I600,
				BorderColor = Theme.Ink.Default,
				BorderWidth = Theme.Metric.BorderThin,
				CornerRadius = 14,
				HeightRequest = 28,
				Padding = new Thickness(10, 0),
				FontFamily = Theme.Type.Mono,
				FontSize = 11,
				Command = model.ShowCommand,
				CommandParameter = status,
			};

			button.Behaviors.Add(new PressFeedbackBehavior { Haptic = false });
			row.Children.Add(button);
		}

		return new ScrollView
		{
			Orientation = ScrollOrientation.Horizontal,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
			Content = row,
		};
	}

	private static IEnumerable<(string Label, PaymentStatus? Status)> Choices()
	{
		yield return (Strings.Get(Strings.PaymentsAll), null);
		yield return (nameof(PaymentStatus.Pending), PaymentStatus.Pending);
		yield return (nameof(PaymentStatus.Paid), PaymentStatus.Paid);
		yield return (nameof(PaymentStatus.NeedsReview), PaymentStatus.NeedsReview);
		yield return (nameof(PaymentStatus.Expired), PaymentStatus.Expired);
	}
}
