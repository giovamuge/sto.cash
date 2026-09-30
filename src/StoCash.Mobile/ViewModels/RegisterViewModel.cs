using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Creating the account, then signing straight into it.
///
/// Registration does not return a session — the API answers with the user —
/// so this signs in immediately afterwards. Making someone type the same
/// credentials twice in a row to get through a door they just built is a
/// gratuitous step.
/// </summary>
internal sealed partial class RegisterViewModel(
	StoCashApiClient api,
	ISessionStore session,
	ISessionFlow flow
) : ObservableObject
{
	[ObservableProperty]
	public partial string Email { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Password { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string DisplayName { get; set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	[ObservableProperty]
	public partial bool Busy { get; set; }

	public bool HasError => Error is not null;

	[RelayCommand]
	private async Task SubmitAsync()
	{
		if (Busy)
		{
			return;
		}

		if (Password.Length < 8)
		{
			Error = Strings.Get(Strings.AuthPasswordTooShort);
			return;
		}

		Busy = true;
		Error = null;

		try
		{
			var name = DisplayName.Trim();
			await api.RegisterAsync(Email.Trim(), Password, name.Length > 0 ? name : null);

			var result = await api.SignInAsync(Email.Trim(), Password);
			await session.WriteTokenAsync(result.Token);

			await flow.EnteredAsync();
		}
		catch (ApiException failure) when (failure.IsConflict)
		{
			Error = Strings.Get(Strings.AuthEmailTaken);
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
		catch (Exception)
		{
			Error = Strings.Get(Strings.CommonGenericError);
		}
		finally
		{
			Busy = false;
		}
	}
}
