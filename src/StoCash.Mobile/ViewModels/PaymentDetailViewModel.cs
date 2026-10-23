using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// One request: its state, the link to send, the emails it caused, what
/// happened on its link, and the decisions only the owner can make.
/// </summary>
internal sealed class PaymentDetailViewModel(
	StoCashApiClient api,
	ISessionFlow flow,
	PublicLinks links
)
{
	private Guid _id;

	public PaymentResponse? Payment { get; private set; }

	public IReadOnlyList<PaymentNoticeResponse> Notices { get; private set; } = [];

	public IReadOnlyList<PaymentLinkEventResponse> Activity { get; private set; } = [];

	public string? Error { get; private set; }

	public string Link => Payment is { } payment ? links.Payment(payment.Token) : string.Empty;

	public async Task LoadAsync(Guid id)
	{
		_id = id;
		await RunAsync(async () =>
		{
			// Independent reads, so they go out together.
			var payment = api.GetPaymentAsync(_id);
			var notices = api.ListNoticesAsync(_id);
			var activity = api.GetActivityAsync(_id);
			await Task.WhenAll(payment, notices, activity);

			Payment = await payment;
			Notices = await notices;
			Activity = await activity;
		});
	}

	public Task ConfirmAsync() => DecideAsync(api.ConfirmPaidAsync);

	public Task DismissAsync() => DecideAsync(api.DismissReviewAsync);

	/// <summary>Paid in cash, or into an account nothing watches.</summary>
	public Task MarkPaidAsync() => DecideAsync(api.MarkPaidAsync);

	private async Task DecideAsync(Func<Guid, CancellationToken, Task<PaymentResponse>> decide)
	{
		await RunAsync(async () => Payment = await decide(_id, CancellationToken.None));
		await LoadAsync(_id);
	}

	private async Task RunAsync(Func<Task> work)
	{
		Error = null;
		try
		{
			await work();
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (ApiUnavailableException)
		{
			Error = "common.unavailableBody";
		}
		catch (Exception)
		{
			Error = "common.genericError";
		}
	}
}
