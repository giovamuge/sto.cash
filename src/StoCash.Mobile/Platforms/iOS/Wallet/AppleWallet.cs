using Foundation;
using PassKit;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Platforms.iOS.Wallet;

/// <summary>
/// Hands a signed pass to Wallet: the system's own add-pass sheet shows it and
/// asks the person, nothing is added without them. False when this device
/// cannot hold passes or the bytes are not a pass Wallet accepts.
/// </summary>
internal static class AppleWallet
{
	internal static bool CanAdd => PKAddPassesViewController.CanAddPasses;

	internal static async Task<bool> AddAsync(byte[] pass)
	{
		var parsed = new PKPass(NSData.FromArray(pass), out var error);
		if (error is not null || NativeStack.Top() is not { } presenter)
		{
			return false;
		}

		var sheet = new PKAddPassesViewController(parsed);
		await presenter.PresentViewControllerAsync(sheet, true);
		return true;
	}
}
