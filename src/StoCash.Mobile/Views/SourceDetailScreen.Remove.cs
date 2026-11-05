using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>Turning detection off, with the reminder that the filter is the owner's to delete.</summary>
internal sealed partial class SourceDetailScreen
{
	private View Remove() =>
		Rows.Group(
			null,
			null,
			Rows.Action(
				Strings.Web("account.detection.disable"),
				() => _ = RemoveAsync(),
				destructive: true
			)
		);

	private async Task RemoveAsync()
	{
		var remove = Strings.Web("account.detection.disable");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("account.detection.disableConfirm"),
			Strings.Web("account.detection.keep"),
			remove
		);
		if (choice == remove && await _model.RemoveAsync())
		{
			await Nav.PopAsync(this);
		}
	}
}
