using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

internal sealed partial class ProfileViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	[ObservableProperty]
	public partial string Email { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string DisplayName { get; set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	public bool HasError => Error is not null;

	[RelayCommand]
	internal async Task LoadAsync()
	{
		try
		{
			var user = await api.MeAsync();
			Email = user.Email;
			DisplayName = user.DisplayName ?? string.Empty;
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await SignOutAsync();
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
	}

	/// <summary>
	/// The API call is best-effort. Whether the server managed to revoke the
	/// session or not, the credential leaves this device — refusing to sign
	/// out because the network is down would be the wrong way round.
	/// </summary>
	[RelayCommand]
	private async Task SignOutAsync()
	{
		try
		{
			await api.SignOutAsync();
		}
		catch (Exception)
		{
			// Nothing to do about it here; the local clear below is what matters.
		}

		await flow.LeftAsync();
	}
}
