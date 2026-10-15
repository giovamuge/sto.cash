using Android.App;
using Android.Content;
using Android.Content.PM;

namespace StoCash.Mobile;

/// <summary>
/// Receives the <c>stocash://gmail</c> link the console hands back at the end
/// of Google's consent (see Services/GmailConsent), closing the Custom Tab and
/// resuming the app's WebAuthenticator call. Declared by attribute, like the
/// rest of the manifest here.
/// </summary>
[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(
	[Intent.ActionView],
	Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
	DataScheme = "stocash",
	DataHost = "gmail"
)]
public sealed class GmailCallbackActivity : WebAuthenticatorCallbackActivity { }
