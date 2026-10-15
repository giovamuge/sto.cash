using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>Who pays: a name for the owner's own list, and an email to send the request to.</summary>
internal sealed partial class RequestDetailsPage
{
	private View? _reminders;

	private View Payer()
	{
		var name = Inputs.Entry(Strings.Web("request.payerNameRow"));
		name.Text = model.PayerName;
		name.TextChanged += (_, args) => model.PayerName = args.NewTextValue ?? "";

		var email = Inputs.Entry(Strings.Web("request.payerEmailRow"), email: true);
		email.Keyboard = Keyboard.Email;
		email.Text = model.PayerEmail;
		email.TextChanged += (_, args) =>
		{
			model.PayerEmail = args.NewTextValue ?? "";
			if (_reminders is not null)
			{
				_reminders.IsVisible = HasEmail;
			}
		};

		var pick = Rows.SymbolButton(
			"person.crop.circle.badge.plus",
			Strings.Web("request.pickContact"),
			async () =>
			{
				if (await contacts.PickAsync() is { } contact)
				{
					name.Text = contact.Name;
					if (contact.Email is { } address)
					{
						email.Text = address;
					}
				}
			}
		);

		return Rows.Group(null, null, Rows.Field(name, pick), Rows.Field(email));
	}

	/// <summary>Only with an email to send them to; its own group, so hiding it leaves no hairline.</summary>
	private View Reminders()
	{
		_reminders = Rows.Group(
			null,
			null,
			Rows.Toggle(
				Strings.Web("request.remindersRow"),
				model.Reminders,
				on => model.Reminders = on
			)
		);
		_reminders.IsVisible = HasEmail;
		return _reminders;
	}

	private bool HasEmail => !string.IsNullOrWhiteSpace(model.PayerEmail);
}
