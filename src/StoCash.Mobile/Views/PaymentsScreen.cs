using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The requests: what needs a person on top, a filter, the list, and one
/// action at the bottom. A new owner sees the three steps to a first request
/// instead of an empty list. Recurring requests are a filter of the same
/// list, and the requests they issue carry ↻ in it.
/// </summary>
internal sealed partial class PaymentsScreen(
	PaymentsViewModel model,
	Func<RequestPage> sheet,
	Func<PaymentDetailScreen> detail,
	Func<ScheduleScreen> schedule,
	Func<AddAccountPage> addAccount,
	Func<ConnectScreen> connect
) : Screen
{
	protected override string? Heading => Strings.Web("payments.title");

	private BarButton? _add;

	/// <summary>The request page last opened, until what it made is shown.</summary>
	private RequestPage? _opened;

	internal override async ValueTask OnShownAsync()
	{
		await model.RefreshAsync();
		await ShowCreatedAsync();
	}

	/// <summary>
	/// The list is the whole screen: a ScrollView as the page's root, holding
	/// the header and the rows, with the Add button in the bar.
	///
	/// Not a CollectionView, and nothing around the scroll view: on iOS 26 the
	/// large title only moves into a translucent bar when the page's root is
	/// the scroll view itself. A CollectionView loses the title outright
	/// (dotnet/maui#33037), and a ScrollView inside a grid or a RefreshView
	/// keeps it large but never shows the compact one — each checked in the
	/// simulator. Pull-to-refresh is UIKit's own control on that scroll view
	/// (<see cref="PullToRefresh"/>), and the rows are a bindable stack,
	/// rebuilt only when the ledger changed (<see cref="PaymentsViewModel.Items"/>).
	/// </summary>
	protected override View Build()
	{
		var rows = new VerticalStackLayout();
		BindableLayout.SetItemTemplate(rows, new DataTemplate(() => PaymentRow.Build(Open)));
		rows.SetBinding(
			BindableLayout.ItemsSourceProperty,
			static (PaymentsViewModel vm) => vm.Items
		);

		var scroll = new ScrollView
		{
			BindingContext = model,
			BackgroundColor = Theme.Role.Background,
			Content = new VerticalStackLayout
			{
				Padding = new Thickness(0, 0, 0, 24),
				Children = { Header(), rows, More() },
			},
		};

		PullToRefresh.Attach(scroll, model.RefreshAsync);
		// The next page is asked for well before the end shows: by the time
		// the finger gets there, the rows are usually in.
		scroll.Scrolled += (_, args) =>
		{
			if (args.ScrollY + scroll.Height >= scroll.ContentSize.Height - 600)
			{
				_ = model.LoadMoreAsync();
			}
		};
		_add = new BarButton(this, Strings.Web("payments.new"), NewRequestAsync);
		model.PropertyChanged += (_, args) =>
		{
			if (args.PropertyName == nameof(PaymentsViewModel.CanCreate))
			{
				_add.IsVisible = model.CanCreate;
			}
		};
		return scroll;
	}

	private void Open(object item)
	{
		if (item is PaymentResponse payment)
		{
			_ = OpenAsync(payment.Id, created: false);
		}
		else if (item is ScheduleResponse recurring)
		{
			var screen = schedule();
			screen.ScheduleId = recurring.Id;
			_ = Nav.PushAsync(this, Chrome.Detail(screen));
		}
	}

	private Task OpenAsync(Guid id, bool created)
	{
		var screen = detail();
		screen.PaymentId = id;
		screen.JustCreated = created;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}

	/// <summary>
	/// Opens the new-request page. What it created is read back when this
	/// screen reappears (<see cref="ShowCreatedAsync"/>), so the owner lands
	/// straight on what was made: the payment with its link to send, or the
	/// recurring request with its first instalment.
	/// </summary>
	private Task NewRequestAsync()
	{
		_opened = sheet();
		return _opened.ShowAsync(this);
	}

	private async Task ShowCreatedAsync()
	{
		if (_opened?.Model is not { } created)
		{
			return;
		}

		_opened = null;
		if (created.CreatedPayment is { } payment)
		{
			await OpenAsync(payment.Id, created: true);
		}
		else if (created.CreatedSchedule is { } recurring)
		{
			var screen = schedule();
			screen.ScheduleId = recurring.Id;
			screen.JustCreated = true;
			await Nav.PushAsync(this, Chrome.Detail(screen));
		}
	}
}
