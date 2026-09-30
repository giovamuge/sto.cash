using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Domain.Payments;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

internal sealed partial class PaymentsViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	public ObservableCollection<PaymentResponse> Payments { get; } = [];

	/// <summary>Payments waiting on a person, whatever filter is showing.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasReview))]
	[NotifyPropertyChangedFor(nameof(ReviewBanner))]
	public partial int ReviewCount { get; set; }

	public bool HasReview => ReviewCount > 0;

	public string ReviewBanner =>
		Ui.Localization.Strings.Web("payments.reviewBanner", ("count", ReviewCount));

	[ObservableProperty]
	public partial bool Busy { get; set; }

	/// <summary>
	/// Null is "all". The filter is part of the read rather than a client-side
	/// slice, so a long ledger does not travel over the network to be thrown
	/// away on the phone.
	/// </summary>
	[ObservableProperty]
	public partial PaymentStatus? Filter { get; set; }

	[ObservableProperty]
	public partial string? Error { get; set; }

	[RelayCommand]
	internal async Task ShowAsync(PaymentStatus? status)
	{
		Filter = status;
		await RefreshAsync();
	}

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
			var payments = await api.ListPaymentsAsync(Filter);
			ReviewCount =
				Filter == PaymentStatus.NeedsReview
					? payments.Count
					: (await api.ListPaymentsAsync(PaymentStatus.NeedsReview)).Count;

			Payments.Clear();
			foreach (var payment in payments)
			{
				Payments.Add(payment);
			}
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			// The session finally aged out. Sending the user back to sign in is
			// the only useful answer; an empty ledger would look like no
			// payments rather than like no session.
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
