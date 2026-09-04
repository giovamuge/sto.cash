using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// The places money can arrive. A payment with no payout account still works,
/// but its payer sees no IBAN and no QR — so this is the first thing worth
/// configuring after signing up.
/// </summary>
internal sealed partial class PayoutAccountsViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	public ObservableCollection<PayoutAccountResponse> Accounts { get; } = [];

	[ObservableProperty]
	public partial bool Busy { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty))]
	public partial bool Loaded { get; set; }

	public bool HasError => Error is not null;

	public bool IsEmpty => Loaded && Accounts.Count == 0;

	[RelayCommand]
	internal async Task RefreshAsync()
	{
		if (Busy)
		{
			return;
		}

		Busy = true;
		Error = null;

		try
		{
			var accounts = await api.ListPayoutAccountsAsync();

			Accounts.Clear();
			foreach (var account in accounts)
			{
				Accounts.Add(account);
			}

			Loaded = true;
			OnPropertyChanged(nameof(IsEmpty));
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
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
