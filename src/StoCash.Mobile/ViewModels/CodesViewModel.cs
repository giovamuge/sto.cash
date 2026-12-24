using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// The console's /link/codes: every payment code, and a draft the edit sheet
/// fills in place for a new one or the one being changed.
/// </summary>
internal sealed partial class CodesViewModel(
	StoCashApiClient api,
	ISessionFlow flow,
	PublicLinks links
)
{
	public IReadOnlyList<PaymentCodeResponse> Codes { get; private set; } = [];

	public IReadOnlyList<PayoutAccountResponse> Accounts { get; private set; } = [];

	/// <summary>The profile's name, the first half of every code's address; null before one exists.</summary>
	public string? Slug { get; private set; }

	public string? Error { get; private set; }

	/// <summary>The code's public address, sto.cash/{slug}/{code}.</summary>
	public string? Link(PaymentCodeResponse code) =>
		Slug is { } slug ? $"{links.Profile(slug)}/{Uri.EscapeDataString(code.Code)}" : null;

	public async Task LoadAsync()
	{
		Error = null;
		try
		{
			var codes = api.ListPaymentCodesAsync();
			var accounts = api.ListPayoutAccountsAsync();
			var profile = api.GetProfileAsync();
			await Task.WhenAll(codes, accounts, profile);
			Codes = await codes;
			Accounts = await accounts;
			Slug = (await profile)?.Slug;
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
