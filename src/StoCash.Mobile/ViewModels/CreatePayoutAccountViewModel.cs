using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Adding a bank account, a PayPal handle or a Satispay handle. The API
/// refuses an account that offers no way to be paid, and refuses an IBAN with
/// no holder name — both are validated there, so this reports rather than
/// duplicates the rule.
/// </summary>
internal sealed partial class CreatePayoutAccountViewModel(StoCashApiClient api) : ObservableObject
{
	[ObservableProperty]
	public partial string DisplayName { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Iban { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string HolderName { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string PayPalHandle { get; set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	public bool HasError => Error is not null;

	internal Func<Task>? Created { get; set; }

	private static string? Trimmed(string value) =>
		value.Trim() is { Length: > 0 } text ? text : null;

	[RelayCommand]
	private async Task SubmitAsync()
	{
		Error = null;

		if (Trimmed(DisplayName) is not { } name)
		{
			Error = Strings.Get(Strings.AccountsNameRequired);
			return;
		}

		try
		{
			await api.CreatePayoutAccountAsync(
				new CreatePayoutAccountRequest(
					name,
					Trimmed(Iban),
					Trimmed(HolderName),
					null,
					Trimmed(PayPalHandle)
				)
			);

			if (Created is { } refresh)
			{
				await refresh();
			}
		}
		catch (ApiException)
		{
			// The API rejects an account with no way to be paid, and an IBAN
			// with no holder. Both arrive here as one message rather than as a
			// guess at which rule was broken.
			Error = Strings.Get(Strings.AccountsInvalid);
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
	}
}
