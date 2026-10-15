using StoCash.Domain.Notifications;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// Which inbox, and how its mail reaches StoCash: forwarding with a filter —
/// the default, no password given — or a direct, read-only connection
/// through Google's consent screen. A mailbox already connected is one tap away, so a second bank
/// never re-types an address or repeats Google's verification.
/// </summary>
internal sealed partial class ConnectScreen
{
	private bool _direct;

	private View EmailStep()
	{
		var step = new VerticalStackLayout { Spacing = 24 };

		if (model.Mailboxes.Count > 0)
		{
			step.Children.Add(
				Rows.Group(
					Strings.Web("connect.email.existing"),
					null,
					[
						.. model.Mailboxes.Select(mailbox =>
							Rows.Row(
								mailbox.Address,
								tapped: () =>
								{
									model.Use(mailbox);
									model.ConfirmForwarding();
									_ = ReloadAsync();
								}
							)
						),
					]
				)
			);
		}

		if (!model.SelfHosted)
		{
			step.Children.Add(
				Rows.Group(
					Strings.Web("connect.email.method"),
					null,
					Choice(
						Strings.Web("connect.email.methods.forward.name"),
						Strings.Web("connect.email.methods.forward.hint"),
						!_direct,
						() => Method(direct: false)
					),
					Choice(
						Strings.Web("connect.email.methods.direct.name"),
						Strings.Web("connect.email.methods.direct.hint"),
						_direct,
						() => Method(direct: true)
					)
				)
			);
		}

		step.Children.Add(_direct ? DirectForm() : ForwardingForm());
		return step;
	}

	private void Method(bool direct)
	{
		_direct = direct;
		Render();
	}

	private View ForwardingForm()
	{
		var address = Inputs.Entry("mario.rossi@gmail.com", email: true);
		address.Keyboard = Keyboard.Email;
		var provider = FilterFormat.Gmail;

		var fields = new List<Forms.Field>
		{
			Forms.Labelled(Strings.Web("connect.email.address"), Inputs.Field(address)),
			Forms.Note(Strings.Web("connect.email.addressHint")),
		};

		if (!model.SelfHosted)
		{
			fields.Add(
				Rows.RadioGroup<FilterFormat>(
					Strings.Web("connect.email.provider"),
					null,
					[
						(
							FilterFormat.Gmail,
							Strings.Web("connect.email.providers.Gmail.name"),
							null
						),
						(
							FilterFormat.Sieve,
							Strings.Web("connect.email.providers.Sieve.name"),
							null
						),
						(
							FilterFormat.Manual,
							Strings.Web("connect.email.providers.Manual.name"),
							null
						),
					],
					provider,
					chosen => provider = chosen
				)
			);
		}

		fields.Add(
			Buttons.Cta(
				Strings.Web("connect.email.submit"),
				new Command(async () =>
				{
					if (
						string.IsNullOrWhiteSpace(address.Text)
						|| !address.Text.Contains('@', StringComparison.Ordinal)
					)
					{
						Render("connect.email.invalid");
						return;
					}

					await DoAsync(() => model.ConnectForwardingAsync(address.Text, provider));
				})
			)
		);

		return Forms.Stack([.. fields]);
	}
}
