using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>Where the home screen leads: a payment, a recurring request, an account.</summary>
internal sealed partial class HomeScreen
{
	private Task OpenPaymentAsync(Guid id, bool created = false)
	{
		var screen = detail();
		screen.PaymentId = id;
		screen.JustCreated = created;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}

	private Task OpenScheduleAsync(Guid id, bool created = false)
	{
		var screen = schedule();
		screen.ScheduleId = id;
		screen.JustCreated = created;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}

	private Task OpenAccountAsync(PayoutAccountResponse item)
	{
		var screen = account();
		screen.AccountId = item.Id;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}
}
