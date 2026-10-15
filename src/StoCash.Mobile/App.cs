using StoCash.Mobile.Services;
using StoCash.Mobile.Ui;

namespace StoCash.Mobile;

/// <summary>
/// The window, and the one decision made before it is useful: signed in or
/// not.
///
/// The window opens on an empty page in the app's own background colour, which
/// is what the launch screen already shows, so the swap a moment later is not
/// a visible flash. Blocking on the keychain read to decide up front would
/// mean mixing a wait into async code on the UI thread — the deadlock the
/// platform guidance is explicit about, in the one place it would be fatal.
/// </summary>
public sealed class App(IServiceProvider services) : Application
{
	protected override Window CreateWindow(IActivationState? activationState)
	{
		// The palette has no dark variants yet (Ui/Theme), so the whole app —
		// system controls included — stays light rather than half dark. iOS
		// also declares it in Info.plist; this covers Android. See DESIGN.md.
		UserAppTheme = AppTheme.Light;

		var window = new Window(new ContentPage { BackgroundColor = Theme.Paper.P100 });

		// Not awaited: the window has to be returned now. Fire-and-forget
		// without a continuation would swallow any failure and leave that
		// empty page on screen with nothing in the log, so the fault is
		// surfaced explicitly.
		_ = StartAsync(window)
			.ContinueWith(
				task => Console.WriteLine($"stocash: startup failed: {task.Exception}"),
				TaskContinuationOptions.OnlyOnFaulted
			);

		return window;
	}

	private async Task StartAsync(Window window)
	{
		var gate = services.GetRequiredService<SessionGate>();
#if DEBUG
		gate.DebugRoute = MauiProgram.DebugRoutes(() => gate.Services);
#endif
		window.Page = await gate.StartAsync();
	}
}
