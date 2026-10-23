using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Where things stand, as a finance app opens: the accounts as cards to swipe
/// through, each with the code a payer scans and whether its payments are
/// detected; what is still to collect and what came in; the actions used
/// most, one tap away; then the latest
/// requests and the recurring ones, each with its own full page behind
/// "See all".
///
/// Only what changed is redrawn: the cards keep their position and their QR
/// images across visits, and the sections below are rebuilt from one read.
/// </summary>
internal sealed partial class HomeScreen(
	HomeViewModel model,
	Func<PaymentsScreen> payments,
	Func<AccountScreen> account,
	Func<AddAccountPage> addAccount,
	Func<RequestPage> request,
	Func<PaymentDetailScreen> detail,
	Func<ScheduleScreen> schedule
) : Screen
{
	private readonly VerticalStackLayout _below = new() { Spacing = 32 };
	private readonly ContentView _attention = new();

	/// <summary>The request page last opened, until what it made is shown.</summary>
	private RequestPage? _opened;

	protected override string? Heading => Strings.Web("home.greetingPlain");

	internal override async ValueTask OnShownAsync()
	{
		await model.RefreshAsync();
		await ShowCreatedAsync();
	}

	protected override View Build()
	{
		model.Changed += Render;
		return new ScrollView
		{
			Content = new VerticalStackLayout
			{
				Spacing = 24,
				Padding = new Thickness(0, 8, 0, 40),
				Children = { Cards(), _attention, _below },
			},
		};
	}

	private void Render()
	{
		// A greeting rather than the app's name (HIG: the title is not the
		// app's name); the tab keeps "Home".
		Title = model.OwnerName is { Length: > 0 } name
			? Strings.Web("home.greeting", ("name", name))
			: Strings.Web("home.greetingPlain");
		ShowCards();

		_attention.Content =
			model.ReviewCount > 0 ? Review()
			: model.Failed ? Notices.Error(Strings.Web("common.genericError"))
			: null;
		_attention.IsVisible = _attention.Content is not null;
		_attention.Padding = new Thickness(Theme.Metric.Gutter, 0);

		_below.Children.Clear();
		_below.Children.Add(Summary());
		_below.Children.Add(Actions());
		_below.Children.Add(Requests());
		if (model.Recurring.Count > 0)
		{
			_below.Children.Add(RecurringSection());
		}
	}

	/// <summary>The payments waiting on a person: tapping shows exactly those.</summary>
	private View Review()
	{
		var row = Rows.Row(
			Strings.Web("payments.reviewBanner", ("count", model.ReviewCount)),
			Strings.Web("payments.reviewHint"),
			leading: Rows.Icon("!", Theme.Role.Danger),
			tapped: () => Open(Ledger.Review),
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

	/// <summary>The full ledger, on the given filter, as its own page.</summary>
	private void Open(Ledger view) =>
		_ = Nav.PushAsync(this, Chrome.Detail(payments().Showing(view)));

	private Task NewRequestAsync()
	{
		if (model.Accounts.Count == 0)
		{
			return addAccount().ShowAsync(this, null);
		}

		_opened = request();
		return _opened.ShowAsync(this);
	}

	/// <summary>Lands on what the request page made, as Requests used to.</summary>
	private async Task ShowCreatedAsync()
	{
		if (_opened?.Model is not { } created)
		{
			return;
		}

		_opened = null;
		if (created.CreatedPayment is { } payment)
		{
			await OpenPaymentAsync(payment.Id, created: true);
		}
		else if (created.CreatedSchedule is { } recurring)
		{
			await OpenScheduleAsync(recurring.Id, created: true);
		}
	}
}
