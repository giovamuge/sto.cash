using StoCash.Mobile.Client;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>Turning the account's detection off.</summary>
internal sealed partial class SourceDetailViewModel
{
	/// <summary>
	/// Stops watching the account; the bank sender and its formats go with the
	/// last account using them, and payments already recorded stay. Returns
	/// false, with the notice set, when it could not be done.
	/// </summary>
	internal async Task<bool> RemoveAsync()
	{
		Notice = null;
		try
		{
			await api.DisableDetectionAsync(_accountId);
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
