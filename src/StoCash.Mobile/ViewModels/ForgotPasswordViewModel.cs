using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Asking for a reset link. The answer is the same for every address — the
/// API does not say which ones have an account — so "sent" means "asked", and
/// the screen words it that way. The new password is chosen on the page the
/// emailed link opens, not here.
/// </summary>
internal sealed partial class ForgotPasswordViewModel(StoCashApiClient api) : ObservableObject
{
	[ObservableProperty]
	public partial string Email { get; set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	[ObservableProperty]
	public partial bool Sent { get; set; }

	[ObservableProperty]
	public partial bool Busy { get; set; }

	public bool HasError => Error is not null;

	[RelayCommand]
	private async Task SubmitAsync()
	{
		var email = Email.Trim();
		if (Busy || email.Length == 0)
		{
			return;
		}

		Busy = true;
		Error = null;
		Sent = false;

		try
		{
			await api.ForgotPasswordAsync(email);
			Sent = true;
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
