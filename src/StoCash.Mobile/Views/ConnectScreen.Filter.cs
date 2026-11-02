using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// The one rule that makes the owner's mailbox forward these banks'
/// notifications — and nothing else — to sto.cash, in their own provider's
/// terms: the console's FilterInstructions. Pressing "done" sends the probe
/// that should come back through it.
/// </summary>
internal sealed partial class ConnectScreen
{
	private const string GmailFilters = "https://mail.google.com/mail/u/0/#settings/filters";
	private const string OutlookRules = "https://outlook.live.com/mail/0/options/mail/rules";

	/// <summary>The subject marker the probe carries, which Outlook needs a rule of its own for.</summary>
	private const string ProbeMarker = "[StoCash-Verify]";

	private View FilterStep()
	{
		var step = new VerticalStackLayout { Spacing = 24 };

		switch (model.Kind)
		{
			case ForwardingKind.Gmail:
				step.Children.Add(Notices.Info(Strings.Get(Strings.ConnectDesktopOnly)));
				step.Children.Add(GmailFilter());
				break;
			case ForwardingKind.Outlook:
				step.Children.Add(OutlookRule());
				break;
			default:
				step.Children.Add(
					Typography.Subhead(
						Strings.Web(
							model.Kind == ForwardingKind.Sieve
								? "connect.filter.sieve"
								: "connect.filter.manual"
						)
					)
				);
				if (model.Filter is { } filter)
				{
					step.Children.Add(Code(filter));
				}
				break;
		}

		step.Children.Add(Typography.Footnote($"🔒 {Strings.Web("connect.filter.privacy")}"));
		step.Children.Add(
			Buttons.Cta(
				$"{Strings.Web("connect.filter.done")} →",
				new Command(async () => await DoAsync(model.SendProbeAsync))
			)
		);
		return step;
	}

	/// <summary>
	/// Gmail imports filters on the website only, so on a phone the file is
	/// handed to the share sheet — to send to the computer, or to save in Files.
	/// </summary>
	private View GmailFilter() =>
		Rows.Group(
			null,
			null,
			Instruction(
				1,
				Strings.Web("connect.filter.gmail.download"),
				() => _ = ShareFilterAsync(model.Mailbox!.Id)
			),
			Instruction(
				2,
				Strings.Web("connect.filter.gmail.open"),
				() => _ = Launcher.Default.OpenAsync(GmailFilters)
			),
			Instruction(3, Strings.Web("connect.filter.gmail.import"))
		);

	/// <summary>
	/// Outlook's rule editor walked through with the values to paste. Two rules
	/// rather than one: its conditions are ANDed, so "from the bank OR the
	/// sto.cash test" cannot be one rule there.
	/// </summary>
	private View OutlookRule() =>
		Rows.Group(
			null,
			null,
			[
				Instruction(
					1,
					Strings.Web("connect.filter.outlook.open"),
					() => _ = Launcher.Default.OpenAsync(OutlookRules)
				),
				Instruction(2, Strings.Web("connect.filter.outlook.senders")),
				.. model
					.Sources.Select(source => source.SenderPattern)
					.Distinct(StringComparer.OrdinalIgnoreCase)
					.Select(sender => Copyable(Strings.Web("banks.senderStrip"), sender)),
				Instruction(3, Strings.Web("connect.filter.outlook.forward")),
				Copyable(Strings.Web("email.addressTitle"), model.Mailbox?.IngestAddress ?? ""),
				Instruction(4, Strings.Web("connect.filter.outlook.marker")),
				Copyable(Strings.Web("connect.steps.verify.label"), ProbeMarker),
			]
		);
}
