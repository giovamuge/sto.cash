namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// Apple's own "Add to Apple Wallet" button. Wallet's guidelines ask for the
/// system button, unaltered, so on iOS this is PKAddPassButton itself
/// (WalletButtonHandler); other platforms have no Apple Wallet and never show it.
/// </summary>
internal sealed class WalletButton : View
{
	public WalletButton()
	{
		HeightRequest = 52;
	}

	/// <summary>Raised when the person taps it.</summary>
	public event EventHandler? Tapped;

	internal void SendTapped() => Tapped?.Invoke(this, EventArgs.Empty);
}
