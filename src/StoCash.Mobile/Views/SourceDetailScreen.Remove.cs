using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>Removing the bank, with the reminder that its filter is the owner's to delete.</summary>
internal sealed partial class SourceDetailScreen
{
	private View Remove() =>
		Rows.Group(
			null,
			Strings.Web("banks.remove.hint"),
			Rows.Action(
				Strings.Web("banks.remove.button"),
				() => _ = RemoveAsync(),
				destructive: true
			)
		);

	private async Task RemoveAsync()
	{
		var remove = Strings.Web("banks.remove.button");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("banks.remove.confirm"),
			Strings.Web("banks.remove.keep"),
			remove
		);
		if (choice == remove && await _model.RemoveAsync())
		{
			await Nav.PopAsync(this);
		}
	}
}
