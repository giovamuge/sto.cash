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
/// The screen factories are Func-typed so the container can build this before
/// the screens that depend on it — the graph is genuinely circular (a screen
/// needs a view model, which needs this, which opens screens) and laziness is
/// what breaks it.
///
/// Crossing the boundary replaces the window's page outright rather than
/// pushing: signed out is not a step back from signed in, and leaving the tab
/// bar on screen behind a sign-in form would say it was.
/// </summary>
internal sealed class SessionGate : ISessionFlow
{
	private readonly ISessionStore _session;
	private readonly Func<SignInScreen> _signIn;
	private readonly Func<PaymentsScreen> _payments;
	private readonly Func<PayoutAccountsScreen> _accounts;
	private readonly Func<LinkScreen> _link;
	private readonly Func<DetectionScreen> _detection;
	private readonly Func<SettingsScreen> _settings;

	public SessionGate(
		ISessionStore session,
		Func<SignInScreen> signIn,
		Func<PaymentsScreen> payments,
		Func<PayoutAccountsScreen> accounts,
		Func<LinkScreen> link,
		Func<DetectionScreen> detection,
		Func<SettingsScreen> settings
	)
	{
		_session = session;
		_signIn = signIn;
		_payments = payments;
		_accounts = accounts;
		_link = link;
		_detection = detection;
		_settings = settings;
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
			var tabs = SignedIn();
			tabs.CurrentPage = tabs.Children[Math.Clamp(tab, 0, tabs.Children.Count - 1)];
			if (
				Environment.GetEnvironmentVariable("STOCASH_DEBUG_ROUTE") is { Length: > 0 } route
				&& DebugRoute is { } open
			)
			{
				// Once. Appearing fires again every time a modal closes, so a
				// handler left attached reopened the screen as soon as it was
				// dismissed — an endless loop of the same sheet.
				async void OpenOnce(object? sender, EventArgs args)
				{
					tabs.Appearing -= OpenOnce;
					try
					{
						await Task.Delay(600);
						await open(route, ((NavigationPage)tabs.CurrentPage).Navigation);
					}
					catch (Exception failure)
					{
						Console.WriteLine($"stocash: debug route {route} failed: {failure}");
					}
				}

				tabs.Appearing += OpenOnce;
			}
			return tabs;
		}
#endif

		return await _session.ReadTokenAsync() is null ? SignedOut() : SignedIn();
	}

#if DEBUG
	/// <summary>Development only: opens a named screen on top of the chosen tab.</summary>
	internal Func<string, INavigation, Task>? DebugRoute { get; set; }
#endif

	public Task EnteredAsync()
	{
		Show(SignedIn());
		return Task.CompletedTask;
	}

	public async Task LeftAsync()
	{
		await _session.ClearAsync();
		Show(SignedOut());
	}

	/// <summary>
	/// The five sections of the console's phone bar, each its own navigation stack so that pushing a
	/// payment inside Payments does not disturb where Settings was left. That
	/// is the platform's model, and the reason a tab remembers its position.
	/// </summary>
	private TabbedPage SignedIn()
	{
		var payments = Chrome.Stack(_payments());
		payments.Title = Strings.Web("nav.payments");

		var accounts = Chrome.Stack(_accounts());
		accounts.Title = Strings.Web("nav.payoutMethods");

		var link = Chrome.Stack(_link());
		link.Title = Strings.Web("nav.link");

		var detection = Chrome.Stack(_detection());
		detection.Title = Strings.Web("nav.detection");

		var settings = Chrome.Stack(_settings());
		settings.Title = Strings.Web("nav.settings");

		return Chrome.Sections(payments, accounts, link, detection, settings);
	}

	/// <summary>
	/// Sign-in is a stack too, so registering pushes onto it and arrives with
	/// a real back button and the swipe gesture, rather than replacing the
	/// screen and leaving no way back.
	/// </summary>
	private NavigationPage SignedOut() => Chrome.Stack(_signIn());

	private static void Show(Page page)
	{
		if (Application.Current?.Windows is [{ } window, ..])
		{
			window.Page = page;
		}
	}
}
