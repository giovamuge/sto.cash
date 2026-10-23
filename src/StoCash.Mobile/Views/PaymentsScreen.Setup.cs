using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>A new owner's three steps to a first request.</summary>
internal sealed partial class PaymentsScreen
{
	/// <summary>
	/// Onboarding is the work itself, not slides before it: three rows, each
	/// opening the step it names, ticked as they are done.
	/// </summary>
	private View Checklist(Setup setup) =>
		Rows.Group(
			Strings.Web("onboarding.title"),
			Strings.Web("onboarding.footer"),
			Step(1, setup.HasAccount, "account", AddAccountAsync),
			Step(2, setup.HasDetection, "detection", ConnectAsync),
			Step(3, false, "request", NewRequestAsync, enabled: setup.HasAccount)
		);

	private View Step(int number, bool done, string key, Func<Task> open, bool enabled = true)
	{
		var mark = done
			? Rows.Icon("✓", Theme.Role.Success)
			: Rows.Icon($"{number}", enabled ? Theme.Role.Accent : Theme.Role.Tertiary);
		return Rows.Row(
			Strings.Web($"onboarding.{key}"),
			Strings.Web($"onboarding.{key}Hint"),
			leading: mark,
			tapped: done || !enabled ? null : () => _ = open(),
			titleColor: done || !enabled ? Theme.Role.Tertiary : null
		);
	}

	private Task AddAccountAsync() => addAccount().ShowAsync(this, null);

	private Task ConnectAsync()
	{
		var screen = connect();
		screen.Start();
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}
}
