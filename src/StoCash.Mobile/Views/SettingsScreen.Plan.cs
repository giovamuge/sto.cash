using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

// The Cloud plan, worded from the console's Settings › Plan.
internal sealed partial class SettingsScreen
{
	/// <summary>The console's Settings › Plan as one row; tapping it opens the operator's payment page.</summary>
	private static View PlanGroup(string plan, PlanResponse current)
	{
		var pro = plan == "pro";
		var limit = current.Limits.PaymentsPerMonth;
		var used = current.Usage.PaymentsThisMonth;
		var payments = limit is { } max
			? Strings.Web("settings.plan.used", ("used", used), ("limit", max))
			: Strings.Web("settings.plan.usedUnlimited", ("used", used));
		var hint = current.UpgradeUrl is null
			? Strings.Web("settings.plan.manual")
			: Strings.Web(pro ? "settings.plan.renewHint" : "settings.plan.upgradeHint");

		return Rows.Group(
			Strings.Web("settings.plan.title"),
			hint,
			Rows.Row(
				Strings.Web(pro ? "settings.plan.pro" : "settings.plan.free"),
				$"{Strings.Web("settings.plan.payments")}: {payments}",
				leading: Rows.Icon("★", Theme.Role.Accent),
				trailing: current.ProUntil is { } until && pro
					? Typography.Body(
						$"{Strings.Web("settings.plan.until")} {until.LocalDateTime:d}",
						Theme.Role.Secondary
					)
					: null,
				tapped: current.UpgradeUrl is { } url
					? () => _ = Launcher.Default.OpenAsync(new Uri(url))
					: null,
				chevron: current.UpgradeUrl is not null
			)
		);
	}
}
