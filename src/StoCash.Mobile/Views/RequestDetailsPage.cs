using StoCash.Mobile.Services;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;
using ScrollView = Microsoft.Maui.Controls.ScrollView;

namespace StoCash.Mobile.Views;

/// <summary>
/// The second page of a request: everything optional, as an inset-grouped
/// list the way Calendar's New Event is — who pays, when, where to — each a
/// row showing its value, changed in place or from a short menu. The amount
/// is the title, so what is being asked for stays in sight; Back returns to
/// it. Create, in the bar, makes the request and closes the sheet.
/// </summary>
internal sealed partial class RequestDetailsPage : ContentPage
{
	private readonly RequestViewModel model;
	private readonly ContactPicker contacts;
	private readonly VerticalStackLayout _list = new()
	{
		Spacing = 28,
		Padding = new Thickness(Theme.Metric.Gutter, 12, Theme.Metric.Gutter, 40),
	};
	private readonly BarButton _create;

	public RequestDetailsPage(RequestViewModel model, ContactPicker contacts)
	{
		this.model = model;
		this.contacts = contacts;
		BackgroundColor = Theme.Role.Background;
		Title = Money.Format(model.ParsedAmount ?? 0, model.Currency);
		_create = new BarButton(this, Strings.Web("request.createShort"), CreateAsync, text: true);
		Render();
		Content = new ScrollView { Content = _list };
		EdgeToEdge.Apply(this);
	}

	/// <summary>Rebuilt after a choice, never while typing — a rebuild would take the keyboard away.</summary>
	private void Render()
	{
		_list.Children.Clear();
		_list.Children.Add(Payer());
		_list.Children.Add(Reminders());
		_list.Children.Add(When());
		_list.Children.Add(Where());
	}

	private async Task CreateAsync()
	{
		_create.IsEnabled = false;
		var failure = await model.SubmitAsync();
		_create.IsEnabled = true;
		if (failure is not null)
		{
			await DisplayAlertAsync(Strings.Web(failure), null, "OK");
			return;
		}

		await Nav.DismissAsync(this);
	}
}
