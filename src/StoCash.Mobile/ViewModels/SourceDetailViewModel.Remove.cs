using StoCash.Mobile.Client;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>Taking the bank off its email.</summary>
internal sealed partial class SourceDetailViewModel
{
	/// <summary>
	/// Removes the bank and its formats; payments already recorded stay.
	/// Returns false, with the notice set, when it could not be removed.
	/// </summary>
	internal async Task<bool> RemoveAsync()
	{
		Notice = null;
		try
		{
			await api.DeleteSourceAsync(_id);
			return true;
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
			return false;
		}
		catch (Exception)
		{
			Notice = Strings.Get(Strings.CommonGenericError);
			return false;
		}
	}
}
