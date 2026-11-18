using Android.App;
using Android.Content;
using Android.Content.PM;

namespace StoCash.Mobile;

/// <summary>
/// Receives the <c>stocash://auth</c> link that ends a sign-in through a
/// provider (see Services/ProviderSignIn), closing the Custom Tab and resuming
/// the app's WebAuthenticator call. The code it carries is useless without the
/// verifier the app kept, which is what makes a claimable scheme acceptable.
/// </summary>
[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(
	[Intent.ActionView],
	Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
	DataScheme = "stocash",
	DataHost = "auth"
)]
public sealed class AuthCallbackActivity : WebAuthenticatorCallbackActivity { }
