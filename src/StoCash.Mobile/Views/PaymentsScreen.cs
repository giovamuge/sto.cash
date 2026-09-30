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
	Func<RequestSheet> sheet,
	Func<PaymentDetailScreen> detail,
	Func<RecurringScreen> recurring,
	Func<ScheduleScreen> schedule
) : Screen
{
	protected override string? Heading => Strings.Web("payments.title");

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
			$"+ {Strings.Web("payments.new")}",
			new Command(async () => await NewRequestAsync())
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
			Header = new VerticalStackLayout
			{
				Spacing = 10,
				Padding = new Thickness(0, 0, 0, 10),
				Children = { Review(), Recurring(), Filters() },
			},
			EmptyView = Forms.Note(Strings.Web("payments.empty")),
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

			await OpenAsync(payment.Id, created: false);
		};

		return list;
	}

	private Task OpenAsync(Guid id, bool created)
	{
		var screen = detail();
		screen.PaymentId = id;
		screen.JustCreated = created;
		return Navigation.PushAsync(Chrome.Detail(screen));
	}

	/// <summary>
	/// After the sheet closes, straight to what was made: the payment with its
	/// link to send, or the recurring request with its first instalment.
	/// </summary>
	private async Task NewRequestAsync()
	{
		var page = sheet();
		await Present(
			page,
			async () =>
			{
				await model.RefreshAsync();
				if (page.Model.CreatedPayment is { } payment)
				{
					await OpenAsync(payment.Id, created: true);
				}
				else if (page.Model.CreatedSchedule is { } created)
				{
					var screen = schedule();
					screen.ScheduleId = created.Id;
					screen.JustCreated = true;
					await Navigation.PushAsync(Chrome.Detail(screen));
				}
			}
		);
	}

	/// <summary>The one number an owner must not miss, drawn in the alert colour.</summary>
	private View Review()
	{
		var banner = Buttons.Danger(
			string.Empty,
			model.ShowCommand,
			Domain.Payments.PaymentStatus.NeedsReview
		);
		banner.SetBinding(Button.TextProperty, static (PaymentsViewModel vm) => vm.ReviewBanner);
		banner.SetBinding(
			VisualElement.IsVisibleProperty,
			static (PaymentsViewModel vm) => vm.HasReview
		);
		return banner;
	}

	private View Recurring() =>
		Buttons.Outline(
			$"↻ {Strings.Web("payments.recurringLink")} →",
			new Command(async () => await Navigation.PushAsync(Chrome.Detail(recurring())))
		);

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
		yield return (Strings.Web("payments.filter.all"), null);
		foreach (
			var status in new[]
			{
				PaymentStatus.Pending,
				PaymentStatus.Paid,
				PaymentStatus.NeedsReview,
				PaymentStatus.Expired,
			}
		)
		{
			yield return (Strings.Web($"payments.filter.{status}"), status);
		}
	}
}
