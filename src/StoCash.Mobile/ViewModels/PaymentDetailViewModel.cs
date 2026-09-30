using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Domain.Payments;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// One payment, and the two decisions only a person can make about it.
///
/// A payment reaches NeedsReview when a tokenless notification matched more
/// than one candidate, or when the message read as something that must not
/// settle anything. Confirming says the money did arrive; dismissing sends it
/// back to Pending. Both exist because guessing was the alternative.
/// </summary>
internal sealed partial class PaymentDetailViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	private Guid _id;

	public ObservableCollection<PaymentLinkEventResponse> Activity { get; } = [];

	/// <summary>
	/// The payment's fields are surfaced as plain properties rather than bound
	/// through it. A compiled binding may only walk property access, so
	/// `Payment!.Amount` is rejected at build time — and flattening is better
	/// anyway, since nothing downstream then has to cope with a null payment.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(NeedsReview))]
	[NotifyPropertyChangedFor(nameof(Token))]
	[NotifyPropertyChangedFor(nameof(Amount))]
	[NotifyPropertyChangedFor(nameof(StatusLabel))]
	public partial PaymentResponse? Payment { get; set; }

	public decimal Amount => Payment?.Amount ?? 0m;

	public string StatusLabel => Payment?.Status.ToString() ?? string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	public bool HasError => Error is not null;

	/// <summary>Only a payment in review offers the two buttons.</summary>
	public bool NeedsReview => Payment?.Status == PaymentStatus.NeedsReview;

	public string Token => Payment?.Token ?? string.Empty;

	internal async Task LoadAsync(Guid id)
	{
		_id = id;
		await RefreshAsync();
	}

	private async Task RefreshAsync()
	{
		try
		{
			// Two independent requests, so they go out together rather than
			// one after the other: awaiting them in sequence would make the
			// screen wait for the sum of two round trips to show either half.
			var payment = api.GetPaymentAsync(_id);
			var activity = api.GetActivityAsync(_id);
			await Task.WhenAll(payment, activity);

			// Awaited rather than read through .Result: both are already
			// complete here, so it costs nothing, and the guidance against
			// mixing blocking calls into async code has no exception for
			// "but I know it finished".
			Payment = await payment;

			Activity.Clear();
			foreach (var entry in await activity)
			{
				Activity.Add(entry);
			}
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
	}

	[RelayCommand]
	private async Task ConfirmAsync() => await DecideAsync(api.ConfirmPaidAsync);

	[RelayCommand]
	private async Task DismissAsync() => await DecideAsync(api.DismissReviewAsync);

	private async Task DecideAsync(Func<Guid, CancellationToken, Task<PaymentResponse>> decide)
	{
		Error = null;

		try
		{
			Payment = await decide(_id, CancellationToken.None);
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (Exception)
		{
			Error = Strings.Get(Strings.CommonGenericError);
		}
	}
}
