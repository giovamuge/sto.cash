using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// The email whose notifications should reach sto.cash, and which kind of
/// mail it is — guessed from the address, since it decides which guide
/// follows, and the owner's to correct: a company domain can be Gmail or
/// Outlook underneath.
/// </summary>
internal sealed partial class ConnectScreen
{
	private string _address = "";
	private ForwardingKind _kind = ForwardingKind.Gmail;
	private bool _kindChosen;

	private View EmailStep()
	{
		var address = Inputs.Entry("mario.rossi@gmail.com", email: true);
		address.Keyboard = Keyboard.Email;
		address.Text = _address;

		var fields = new List<Forms.Field>
		{
			Forms.Labelled(Strings.Web("connect.email.address"), Inputs.Field(address)),
			Forms.Note(Strings.Web("connect.email.addressHint")),
		};

		if (!model.SelfHosted)
		{
			fields.Add(
				Rows.RadioGroup<ForwardingKind>(
					Strings.Web("connect.email.provider"),
					null,
					[
						.. Enum.GetValues<ForwardingKind>()
							.Select(option =>
								(
									option,
									Strings.Web($"connect.email.kinds.{option}.name"),
									(string?)Strings.Web($"connect.email.kinds.{option}.hint")
								)
							),
					],
					_kind,
					chosen =>
					{
						_kind = chosen;
						_kindChosen = true;
					}
				)
			);
			// A guess only until the owner picks one by hand.
			address.Unfocused += (_, _) =>
			{
				_address = address.Text ?? "";
				var guess = ForwardingKinds.Guess(_address);
				if (!_kindChosen && guess != _kind)
				{
					_kind = guess;
					Render();
				}
			};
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

					await DoAsync(() => model.ConnectAsync(address.Text, _kind));
				})
			)
		);

		return Forms.Stack([.. fields]);
	}
}
