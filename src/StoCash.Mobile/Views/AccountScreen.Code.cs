using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// The account's code at full size, for a payer standing in front of the
/// owner, and — on iOS, when the server can sign passes and the device can
/// hold them — Apple's "Add to Apple Wallet" button, so the same code is one
/// double-click of the side button away.
/// </summary>
internal sealed partial class AccountScreen
{
	private bool? _walletAvailable;

	private View? Code(PayoutAccountResponse account, PayoutKind kind)
	{
		if (AccountQr.PayloadFor(account) is not { } payload)
		{
			return null;
		}

		var png = LinkQr.Png(payload);
		var image = new Image
		{
			Source = ImageSource.FromStream(() => new MemoryStream(png)),
			WidthRequest = 220,
			HeightRequest = 220,
			HorizontalOptions = LayoutOptions.Center,
		};
		SemanticProperties.SetDescription(image, Strings.Web("share.qr"));

		var hint = Typography.Footnote(
			Strings.Web(
				kind == PayoutKind.Bank
					? "payoutMethods.code.scanBank"
					: "payoutMethods.code.scanLink"
			)
		);
		hint.HorizontalTextAlignment = TextAlignment.Center;

		var body = new VerticalStackLayout { Spacing = 14, Children = { image, hint } };
#if IOS
		if (_walletAvailable == true && Platforms.iOS.Wallet.AppleWallet.CanAdd)
		{
			var wallet = new WalletButton();
			wallet.Tapped += async (_, _) => await AddToWalletAsync(account.Id);
			body.Children.Add(wallet);
		}
#endif
		return Surfaces.Card(body);
	}

	/// <summary>Asked once per visit; a failure only means no button.</summary>
	private async Task ReadWalletAsync()
	{
#if IOS
		if (_walletAvailable is not null)
		{
			return;
		}

		try
		{
			_walletAvailable = (await model.Api.GetWalletStatusAsync()).Available;
		}
		catch (Exception)
		{
			_walletAvailable = false;
		}
#else
		_walletAvailable = false;
		await Task.CompletedTask;
#endif
	}

#if IOS
	private async Task AddToWalletAsync(Guid accountId)
	{
		try
		{
			var pass = await model.Api.GetWalletPassAsync(accountId);
			if (await Platforms.iOS.Wallet.AppleWallet.AddAsync(pass))
			{
				return;
			}
		}
		catch (Exception)
		{
			// Shown below, as a failed add.
		}

		await DisplayAlertAsync(Strings.Web("payoutMethods.code.walletFailed"), null, "OK");
	}
#endif
}
