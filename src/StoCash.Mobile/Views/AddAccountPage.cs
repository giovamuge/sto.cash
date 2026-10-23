using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using Page = Microsoft.Maui.Controls.Page;
using ScrollView = Microsoft.Maui.Controls.ScrollView;

namespace StoCash.Mobile.Views;

/// <summary>
/// Adding an account is two questions, asked one at a time: which kind, then
/// its details. The kind is a short list, each with what it will ask for;
/// choosing one pushes its form inside the same modal, so Back returns to the
/// choice and Cancel leaves the whole flow. Saving closes it.
/// </summary>
internal sealed class AddAccountPage : ContentPage
{
	private readonly Func<PayoutMethodPage> _form;
	private string? _ownerName;

	public AddAccountPage(Func<PayoutMethodPage> form)
	{
		// A sheet, declared by the page itself — honoured by the native
		// presentation on iOS (NativeModal), ignored elsewhere.
		On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet);
		_form = form;
		Title = Strings.Web("payoutMethods.add.title");
		BackgroundColor = Theme.Role.Background;
		Content = new ScrollView
		{
			Content = new VerticalStackLayout
			{
				Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
				Children = { Kinds() },
			},
		};
	}

	/// <param name="ownerName">The default holder of a new IBAN, when known.</param>
	internal Task ShowAsync(Page from, string? ownerName)
	{
		_ownerName = ownerName;
		return Nav.PresentAsync(from, this);
	}

	private View Kinds() =>
		Rows.Group(
			null,
			Strings.Web("payoutMethods.add.choose"),
			[
				.. PayoutKinds.All.Select(kind =>
				{
					var key = PayoutMethodPage.Key(kind);
					return Rows.Row(
						Strings.Web($"payoutMethods.kind.{key}"),
						Strings.Web($"payoutMethods.kindHint.{key}"),
						leading: Marks.Method(kind, 30),
						tapped: () => _ = OpenAsync(kind)
					);
				}),
			]
		);

	private Task OpenAsync(PayoutKind kind)
	{
		var form = _form();
		form.Prepare(kind, null, null, _ownerName);
		return Nav.PushAsync(this, form);
	}
}
