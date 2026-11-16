using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.ViewModels;

/// <summary>Saving the draft the edit sheet holds.</summary>
internal sealed partial class LinkViewModel
{
	/// <summary>Saves the profile, then the code. A message key on failure.</summary>
	public async Task<string?> SaveAsync()
	{
		if (Selected.Count == 0)
		{
			return "link.errors.noAccounts";
		}

		if (Passcode == PasscodeChoice.Set && (Code.Length != 6 || !Code.All(char.IsAsciiDigit)))
		{
			return "link.errors.passcode";
		}

		try
		{
			Profile = await api.SaveProfileAsync(
				new SaveProfileRequest(
					LinkSlug.From(Slug),
					DisplayName.Trim(),
					Message.Trim() is { Length: > 0 } message ? message : null,
					[
						.. Accounts
							.Where(account => Selected.Contains(account.Id))
							.Select(account => account.Id),
					],
					Published
				)
			);

			if (Passcode != PasscodeChoice.Keep)
			{
				await api.SetProfilePasscodeAsync(Passcode == PasscodeChoice.Set ? Code : null);
				Profile = await api.GetProfileAsync();
			}

			Passcode = PasscodeChoice.Keep;
			Code = string.Empty;
			return null;
		}
		catch (ApiException failure) when (failure.IsConflict)
		{
			return "link.errors.taken";
		}
		catch (ApiUnavailableException)
		{
			return "common.unavailableBody";
		}
		catch (ApiException)
		{
			return "link.errors.invalid";
		}
	}
}
