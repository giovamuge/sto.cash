using StoCash.Domain.Notifications;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// Which inbox, and how its mail reaches StoCash: forwarding with a filter —
/// the default, no password given — or a direct connection with an app
/// password. A mailbox already connected is one tap away, so a second bank
/// never re-types an address or repeats Google's verification.
/// </summary>
internal sealed partial class ConnectScreen
{
	private bool _direct;

	private View EmailStep()
	{
		var step = new VerticalStackLayout { Spacing = 12 };

		if (model.Mailboxes.Count > 0)
		{
			step.Children.Add(Surfaces.MicroLabel(Strings.Web("connect.email.existing")));
			foreach (var mailbox in model.Mailboxes)
			{
				step.Children.Add(
					Tiles.Build(
						null,
						mailbox.Address,
						null,
						() =>
						{
							model.Use(mailbox);
							model.ConfirmForwarding();
							_ = ReloadAsync();
						}
					)
				);
			}
		}

		if (!model.SelfHosted)
		{
			step.Children.Add(Surfaces.MicroLabel(Strings.Web("connect.email.method")));
			step.Children.Add(
				Tiles.Build(
					null,
					Strings.Web("connect.email.methods.forward.name"),
					Strings.Web("connect.email.methods.forward.hint"),
					() =>
					{
						_direct = false;
						Render();
					},
					selected: !_direct
				)
			);
			step.Children.Add(
				Tiles.Build(
					null,
					Strings.Web("connect.email.methods.direct.name"),
					Strings.Web("connect.email.methods.direct.hint"),
					() =>
					{
						_direct = true;
						Render();
					},
					selected: _direct
				)
			);
		}

		step.Children.Add(_direct ? DirectForm() : ForwardingForm());
		return step;
	}

	private View ForwardingForm()
	{
		var address = Inputs.Entry("mario.rossi@gmail.com", email: true);
		address.Keyboard = Keyboard.Email;
		var provider = FilterFormat.Gmail;

		var form = new VerticalStackLayout
		{
			Spacing = 10,
			Children =
			{
				Surfaces.MicroLabel(Strings.Web("connect.email.address")),
				Inputs.Field(address),
				Forms.Note(Strings.Web("connect.email.addressHint")),
			},
		};

		if (!model.SelfHosted)
		{
			form.Children.Add(Surfaces.MicroLabel(Strings.Web("connect.email.provider")));
			form.Children.Add(
				Pills.Choice<FilterFormat>(
					[
						(FilterFormat.Gmail, Strings.Web("connect.email.providers.Gmail.name")),
						(FilterFormat.Sieve, Strings.Web("connect.email.providers.Sieve.name")),
						(FilterFormat.Manual, Strings.Web("connect.email.providers.Manual.name")),
					],
					provider,
					chosen => provider = chosen
				)
			);
		}

		form.Children.Add(
			Buttons.Cta(
				$"{Strings.Web("connect.email.submit")} →",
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

		return form;
	}

	/// <summary>
	/// The one place the user hands over a credential, so what StoCash will and
	/// will not do with it is stated right above the button.
	/// </summary>
	private View DirectForm()
	{
		var address = Inputs.Entry("mario.rossi@gmail.com", email: true);
		address.Keyboard = Keyboard.Email;
		var password = Inputs.Entry("abcd efgh ijkl mnop", password: true);
		var host = Inputs.Entry("imap.example.com");
		var hostField = Inputs.Field(host);
		hostField.IsVisible = false;
		var help = new VerticalStackLayout { Spacing = 8, IsVisible = false };

		address.Unfocused += async (_, _) =>
		{
			if (address.Text?.Contains('@', StringComparison.Ordinal) != true)
			{
				return;
			}

			var preset = await model.Api.GetDirectPresetAsync(address.Text.Trim());
			hostField.IsVisible = preset.Host is null;
			help.Children.Clear();
			help.IsVisible = preset.AppPasswordHelp is not null;
			if (preset.AppPasswordHelp is { } link)
			{
				help.Children.Add(Forms.Note($"1. {Strings.Web("connect.direct.step1")}"));
				help.Children.Add(
					Buttons.Outline(
						$"{Strings.Web("connect.direct.openAppPasswords")} ↗",
						new Command(async () => await Launcher.Default.OpenAsync(link))
					)
				);
				help.Children.Add(Forms.Note($"2. {Strings.Web("connect.direct.step2")}"));
				help.Children.Add(Forms.Note($"3. {Strings.Web("connect.direct.step3")}"));
			}
		};

		var promises = new VerticalStackLayout
		{
			Spacing = 4,
			Children =
			{
				Forms.Note($"🔒 {Strings.Web("connect.direct.promise.readOnly")}"),
				Forms.Note($"🔎 {Strings.Web("connect.direct.promise.onlyMatching")}"),
				Forms.Note($"🗝 {Strings.Web("connect.direct.promise.encrypted")}"),
				Forms.Note($"↩ {Strings.Web("connect.direct.promise.revoke")}"),
			},
		};

		return new VerticalStackLayout
		{
			Spacing = 10,
			Children =
			{
				Surfaces.MicroLabel(Strings.Web("connect.direct.address")),
				Inputs.Field(address),
				help,
				hostField,
				Surfaces.MicroLabel(Strings.Web("connect.direct.password")),
				Inputs.Field(password),
				Inputs.Reveal(password),
				Surfaces.Card(promises, Theme.Paper.P50),
				Buttons.Cta(
					$"{Strings.Web("connect.direct.submit")} →",
					new Command(async () =>
					{
						if (
							string.IsNullOrWhiteSpace(address.Text)
							|| string.IsNullOrWhiteSpace(password.Text)
						)
						{
							Render("connect.direct.errors.invalid");
							return;
						}

						await DoAsync(() =>
							model.ConnectDirectAsync(address.Text, password.Text, host.Text)
						);
					})
				),
			},
		};
	}
}
