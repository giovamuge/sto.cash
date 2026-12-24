using Android.App;
using Android.Content;
using Android.Content.PM;

namespace StoCash.Mobile;

/// <summary>
/// Receives the <c>stocash://bank</c> link the console hands back at the end
/// of a bank consent (see Services/BankConsent), closing the Custom Tab and
/// resuming the app's WebAuthenticator call.
/// </summary>
[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(
	[Intent.ActionView],
	Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
	DataScheme = "stocash",
	DataHost = "bank"
)]
public sealed class BankCallbackActivity : WebAuthenticatorCallbackActivity { }
