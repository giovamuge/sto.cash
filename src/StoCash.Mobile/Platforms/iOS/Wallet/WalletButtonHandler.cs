using Microsoft.Maui.Handlers;
using PassKit;
using StoCash.Mobile.Ui.Components;

namespace StoCash.Mobile.Platforms.iOS.Wallet;

/// <summary>The system's PKAddPassButton behind <see cref="WalletButton"/>.</summary>
internal sealed class WalletButtonHandler() : ViewHandler<WalletButton, PKAddPassButton>(Mapper)
{
	private static readonly PropertyMapper<WalletButton, WalletButtonHandler> Mapper = new(
		ViewMapper
	);

	protected override PKAddPassButton CreatePlatformView() => new(PKAddPassButtonStyle.Black);

	protected override void ConnectHandler(PKAddPassButton platformView)
	{
		base.ConnectHandler(platformView);
		platformView.TouchUpInside += OnTouch;
	}

	protected override void DisconnectHandler(PKAddPassButton platformView)
	{
		platformView.TouchUpInside -= OnTouch;
		base.DisconnectHandler(platformView);
	}

	private void OnTouch(object? sender, EventArgs args) => VirtualView?.SendTapped();
}
