using StoCash.Mobile.Client;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.Views;

namespace StoCash.Mobile.Services;

/// <summary>
/// Owns both crossings of the sign-in boundary, and the sections the app is
/// divided into once past it.
///
/// There is no refresh token, and none is needed: the API slides a session's
/// idle deadline on every authenticated request, up to an absolute ceiling.
/// Using the app is what keeps it alive. What this handles is the day it has
/// not been used for long enough.
///
/// Each side of the boundary gets its own DI scope, thrown away when it is
/// crossed: nothing one account loaded can show up, however briefly, under
/// the next account on the same phone — which singletons used to allow. The
/// gate decides which scope is current, so it alone resolves pages from it.
/// </summary>
internal sealed partial class SessionGate(ISessionStore session, IServiceScopeFactory scopes)
	: ISessionFlow
{
	private readonly ISessionStore _session = session;
	private IServiceScope _scope = scopes.CreateScope();
	private IServiceScope? _ended;

	/// <summary>The current session's services: what the debug routes open screens from.</summary>
	internal IServiceProvider Services => _scope.ServiceProvider;

	private T Get<T>()
		where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

	/// <summary>Starts a new scope; the old one is disposed once its pages are off screen.</summary>
	private void Renew()
	{
		_ended?.Dispose();
		_ended = _scope;
		_scope = scopes.CreateScope();
	}

	/// <summary>
	/// A stored token decides which page opens, not whether it is still valid.
	/// That is the API's answer to give, on the first call a screen makes —
	/// asking here would put a round trip in front of every launch.
	/// </summary>
	internal async Task<Page> StartAsync()
	{
#if DEBUG
		// Development only, never compiled into a release: lets a simulator
		// run open signed in on a chosen tab, so screens can be checked
		// without driving the UI by hand. Passed with SIMCTL_CHILD_ variables.
		if (Environment.GetEnvironmentVariable("STOCASH_DEBUG_TOKEN") is { Length: > 0 } token)
		{
			await _session.WriteTokenAsync(token);
		}

		if (
			await _session.ReadTokenAsync() is not null
			&& int.TryParse(Environment.GetEnvironmentVariable("STOCASH_DEBUG_TAB"), out var tab)
		)
		{
			return DebugSignedIn(tab, Environment.GetEnvironmentVariable("STOCASH_DEBUG_ROUTE"));
		}
#endif

		return await _session.ReadTokenAsync() is null ? SignedOut() : SignedIn();
	}

	public Task EnteredAsync()
	{
		Renew();
		Show(SignedIn());
		return Task.CompletedTask;
	}

	public async Task LeftAsync()
	{
		await _session.ClearAsync();
		Renew();
		Show(SignedOut());
	}

	/// <summary>
	/// The four sections of the console's phone bar, each its own navigation
	/// stack so that pushing a payment from Home does not disturb where
	/// Profile was left. On iOS the tab bar and the stacks are UIKit's own
	/// (NativeTabs — .NET MAUI's NavigationPage loses large titles on iOS 26);
	/// elsewhere .NET MAUI's TabbedPage and NavigationPage, with the console's
	/// bundled icons.
	/// </summary>
	private Page SignedIn()
	{
#if IOS
		return new NativeRoot(() =>
			NativeTabs.Create(
				(Get<HomeScreen>(), Strings.Web("nav.home"), "house.fill"),
				(
					Get<PayoutAccountsScreen>(),
					Strings.Web("nav.payoutMethods"),
					"building.columns.fill"
				),
				(Get<PublicProfileScreen>(), Strings.Web("nav.profile"), "person.crop.circle.fill")
			)
		);
#else
		var payments = Chrome.Stack(Get<HomeScreen>());
		payments.Title = Strings.Web("nav.home");
		payments.IconImageSource = "tab_requests.png";

		var accounts = Chrome.Stack(Get<PayoutAccountsScreen>());
		accounts.Title = Strings.Web("nav.payoutMethods");
		accounts.IconImageSource = "tab_accounts.png";

		var profile = Chrome.Stack(Get<PublicProfileScreen>());
		profile.Title = Strings.Web("nav.profile");
		profile.IconImageSource = "tab_link.png";

		return Chrome.Sections(payments, accounts, profile);
#endif
	}

	/// <summary>
	/// Sign-in is a stack too, so registering pushes onto it and arrives with
	/// a real back button and the swipe gesture, rather than replacing the
	/// screen and leaving no way back.
	/// </summary>
	private Page SignedOut()
	{
#if IOS
		return new NativeRoot(() => NativeStack.Create(Get<SignInScreen>()));
#else
		return Chrome.Stack(Get<SignInScreen>());
#endif
	}

	private void Show(Page page)
	{
		if (Application.Current?.Windows is [{ } window, ..])
		{
			window.Page = page;
		}

		_ended?.Dispose();
		_ended = null;
	}
}
