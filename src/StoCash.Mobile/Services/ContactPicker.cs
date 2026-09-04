namespace StoCash.Mobile.Services;

/// <summary>
/// Pulls one name out of the address book, through the system picker.
///
/// The system picker rather than a contacts read: on iOS presenting
/// CNContactPickerViewController needs no permission at all, because the user
/// chooses the person and only that person is handed back. Asking for the
/// address book to show a list of our own would give this app every contact on
/// the phone in order to use one of them.
///
/// Only the display name is kept. It becomes Payment.PayerName, which the
/// domain describes as a label the owner reads back — not an identity, never
/// shown to the payer, and nothing matches on it.
/// </summary>
internal sealed class ContactPicker
{
	public async Task<string?> PickNameAsync()
	{
		try
		{
			// Fully qualified: iOS ships a Contacts namespace of its own.
			var picker = Microsoft.Maui.ApplicationModel.Communication.Contacts.Default;
			var contact = await picker.PickContactAsync();
			if (contact is null)
			{
				return null;
			}

			var name = contact.DisplayName?.Trim();
			return string.IsNullOrEmpty(name) ? null : name;
		}
		catch (Exception)
		{
			// Cancelled, or no address book on this device. Typing the name is
			// always available, so this is not worth surfacing as an error.
			return null;
		}
	}
}
