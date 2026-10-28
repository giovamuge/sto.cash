using StoCash.Domain.Notifications;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>The rule that forwards only this bank's mail, the check that it works, and the end.</summary>
internal sealed partial class ConnectScreen
{
	private const string GmailFilters = "https://mail.google.com/mail/u/0/#settings/filters";

	/// <summary>
	/// Gmail imports filters on the website only, so on a phone the file is
	/// handed to the share sheet — to send to the computer, or to save in Files.
	/// </summary>
	private View FilterStep()
	{
		var source = model.Source!;
		var step = new VerticalStackLayout { Spacing = 24 };

		if (source.FilterFormat == FilterFormat.Gmail)
		{
			step.Children.Add(Notices.Info(Strings.Get(Strings.ConnectDesktopOnly)));
			step.Children.Add(
				Rows.Group(
					null,
					null,
					Instruction(
						1,
						Strings.Web("connect.filter.gmail.download"),
						() => _ = ShareFilterAsync(source.Id)
					),
					Instruction(
						2,
						Strings.Web("connect.filter.gmail.open"),
						() => _ = Launcher.Default.OpenAsync(GmailFilters)
					),
					Instruction(3, Strings.Web("connect.filter.gmail.import"))
				)
			);
		}
		else
		{
			step.Children.Add(
				Typography.Subhead(
					Strings.Web(
						source.FilterFormat == FilterFormat.Sieve
							? "connect.filter.sieve"
							: "connect.filter.manual"
					)
				)
			);
			if (model.Filter is { } filter)
			{
				step.Children.Add(Code(filter));
			}
		}

		step.Children.Add(Typography.Footnote(Strings.Web("connect.filter.privacy")));
		step.Children.Add(
			Buttons.Cta(
				Strings.Web("connect.filter.done"),
				new Command(async () => await DoAsync(model.SendProbeAsync))
			)
		);
		return step;
	}

	private View VerifyStep() =>
		new VerticalStackLayout
		{
			Spacing = 24,
			Children =
			{
				new ActivityIndicator
				{
					IsRunning = true,
					HorizontalOptions = LayoutOptions.Center,
				},
				Rows.Group(
					null,
					Strings.Web("connect.verify.hint"),
					Rows.Row(Strings.Web("connect.verify.waiting")),
					Rows.Action(
						Strings.Web("connect.verify.resend"),
						() => _ = DoAsync(model.SendProbeAsync)
					),
					Rows.Action(
						Strings.Web("connect.verify.backToFilter"),
						() =>
						{
							model.BackToFilter();
							_ = ReloadAsync();
						}
					)
				),
				Inbox(),
			},
		};

	/// <summary>
	/// The end, and the two things worth doing next: ask someone for money now
	/// that it will be noticed, or add another bank to the same mailbox.
	/// </summary>
	private View DoneStep()
	{
		var another = Buttons.Plain(
			$"+ {Strings.Web("connect.done.anotherBank")}",
			new Command(() =>
			{
				model.AnotherBank();
				_picked = null;
				_custom = false;
				Render();
			})
		);
		another.HorizontalOptions = LayoutOptions.Center;
		return new VerticalStackLayout
		{
			Spacing = 16,
			Children =
			{
				Notices.Success(
					Strings.Web("connect.done.message", ("bank", model.Source?.DisplayName ?? ""))
				),
				Buttons.Cta(
					Strings.Web("connect.done.newRequest"),
					new Command(async () => await Nav.PopToRootAsync(this))
				),
				another,
			},
		};
	}
}
