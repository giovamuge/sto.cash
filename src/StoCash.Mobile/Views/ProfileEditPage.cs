using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Creating or editing the public profile, as a sheet: everything on one
/// page, Cancel and Save side by side in the bar. Visibility and the code are
/// not here — they are switches on the Profile tab, saved as they change.
/// </summary>
internal sealed partial class ProfileEditPage : ContentPage
{
	private readonly LinkViewModel model;
	private (string Slug, string Name, string Message, int Accounts) _opened;

	public ProfileEditPage(LinkViewModel model)
	{
		this.model = model;
		BackgroundColor = Theme.Role.Background;
	}

	/// <summary>Presented over <paramref name="from"/>, built from the draft as it stands.</summary>
	internal Task ShowAsync(Page from)
	{
		Title = Strings.Web(model.Profile is null ? "profile.create" : "profile.edit");
		_opened = Snapshot();
		Render(null);
		return Nav.PresentAsync(
			from,
			this,
			() => Snapshot() != _opened,
			(Strings.Web("common.save"), SaveAsync)
		);
	}

	private (string, string, string, int) Snapshot() =>
		(model.Slug, model.DisplayName, model.Message, model.Selected.Count);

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
		page.Children.Add(NameFields());
		page.Children.Add(ShowFields());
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
