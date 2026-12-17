using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Creating or changing a payment code, as a sheet: for an existing code its
/// link first, ready to copy, then every setting. The price is set here only —
/// the link can add labels, never an amount.
/// </summary>
internal sealed partial class CodeEditPage : ContentPage
{
	private readonly CodesViewModel model;
	private string _opened = string.Empty;

	public CodeEditPage(CodesViewModel model)
	{
		this.model = model;
		BackgroundColor = Theme.Role.Background;
	}

	/// <summary>Presented over <paramref name="from"/>, built from the draft as it stands.</summary>
	internal Task ShowAsync(Page from)
	{
		Title = model.Editing?.Code ?? Strings.Web("codes.newTitle");
		_opened = Snapshot();
		Render(null);
		return Nav.PresentAsync(
			from,
			this,
			() => Snapshot() != _opened,
			(Strings.Web("common.save"), SaveAsync)
		);
	}

	private string Snapshot() =>
		string.Join(
			'|',
			model.Code,
			model.Title,
			model.Amount,
			model.Currency,
			model.AccountId,
			model.MaxQuantity,
			model.ValidUntil,
			model.MaxPayments,
			model.IsActive
		);

	private void Render(string? error)
	{
		var page = new VerticalStackLayout
		{
			Spacing = 28,
			Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 40),
		};
		if (error is not null)
		{
			page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		if (model.Editing is { } code && model.Link(code) is { } link)
		{
			page.Children.Add(LinkGroup(link, code.IssuedCount));
		}

		page.Children.Add(PriceFields());
		page.Children.Add(LimitRows());
		Content = new ScrollView { Content = page };
		EdgeToEdge.Apply(this);
	}

	private async Task SaveAsync()
	{
		if (await model.SaveAsync() is { } failure)
		{
			Render(failure);
			return;
		}

		await Nav.DismissAsync(this);
	}
}
