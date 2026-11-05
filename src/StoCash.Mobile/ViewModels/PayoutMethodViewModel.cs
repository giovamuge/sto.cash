using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Adding or editing one way to be paid. Only what cannot be inferred is asked:
/// the bank comes from the IBAN, the holder defaults to the owner's own name,
/// and the account's name defaults to the bank or the service. The API owns
/// the rules (check digits, holder required); this shapes the input.
/// </summary>
internal sealed class PayoutMethodViewModel(StoCashApiClient api)
{
	public PayoutKind Kind { get; set; }

	public PayoutAccountResponse? Editing { get; set; }

	public string Value { get; set; } = string.Empty;

	public string Holder { get; set; } = string.Empty;

	public string Bic { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	/// <summary>Null when nothing is typed yet; false only once a full IBAN is wrong.</summary>
	public bool CanSave => Kind != PayoutKind.Bank || IbanText.IsValid(Value);

	/// <summary>A message key from the console's catalogue, or null on success.</summary>
	public async Task<string?> SaveAsync()
	{
		var request = Build();
		try
		{
			if (Editing is { } account)
			{
				await api.UpdatePayoutAccountAsync(account.Id, request);
			}
			else
			{
				await api.CreatePayoutAccountAsync(request);
			}

			return null;
		}
		catch (ApiUnavailableException)
		{
			return "common.unavailableBody";
		}
		catch (ApiException failure) when (failure.IsEmailNotVerified)
		{
			return "common.verifyEmailRequired";
		}
		catch (ApiException)
		{
			return "payoutMethods.invalid";
		}
	}

	private CreatePayoutAccountRequest Build()
	{
		var bank = Kind == PayoutKind.Bank ? BankDirectory.FromIban(Value) : null;
		var name =
			Trimmed(Name)
			?? bank?.Name
			?? Kind switch
			{
				PayoutKind.PayPal => "PayPal",
				PayoutKind.Revolut => "Revolut",
				PayoutKind.Satispay => "Satispay",
				_ => Ui.Localization.Strings.Web("payoutMethods.kind.iban"),
			};

		var handle = Kind == PayoutKind.Bank ? null : PayoutInput.HandleFrom(Value);
		return new CreatePayoutAccountRequest(
			name,
			Kind == PayoutKind.Bank ? IbanText.Normalize(Value) : null,
			Kind == PayoutKind.Bank ? Trimmed(Holder) : null,
			Kind == PayoutKind.Bank ? Trimmed(Bic) : null,
			Kind == PayoutKind.PayPal ? handle : null,
			Kind == PayoutKind.Satispay ? handle : null,
			Kind == PayoutKind.Revolut ? handle : null
		);
	}

	private static string? Trimmed(string value) =>
		value.Trim() is { Length: > 0 } text ? text : null;
}
