using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

internal sealed partial class CreatePaymentViewModel(StoCashApiClient api, ContactPicker contacts)
	: ObservableObject
{
	[ObservableProperty]
	public partial string Amount { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string PayerName { get; set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasToken))]
	public partial string? IssuedToken { get; set; }

	public bool HasError => Error is not null;

	public bool HasToken => IssuedToken is not null;

	internal Func<Task>? Created { get; set; }

	/// <summary>
	/// Both separators are accepted. An Italian keyboard produces a comma and
	/// a correct amount typed that way must not read as invalid — the same
	/// reason the web form parses it by hand instead of using a number input.
	/// </summary>
	internal static bool TryParseAmount(string text, out decimal amount) =>
		decimal.TryParse(
			text.Replace(',', '.'),
			NumberStyles.AllowDecimalPoint,
			CultureInfo.InvariantCulture,
			out amount
		)
		&& amount > 0;

	/// <summary>
	/// Picks the payer out of the address book. Only the name is taken, and
	/// only if the user chose someone — cancelling leaves what was typed.
	/// </summary>
	[RelayCommand]
	private async Task PickPayerAsync()
	{
		if (await contacts.PickNameAsync() is { } name)
		{
			PayerName = name;
		}
	}

	[RelayCommand]
	private async Task SubmitAsync()
	{
		if (!TryParseAmount(Amount, out var amount))
		{
			Error = Strings.Get(Strings.PaymentsAmountInvalid);
			return;
		}

		Error = null;

		try
		{
			var name = PayerName.Trim();
			var created = await api.CreatePaymentAsync(
				new CreatePaymentRequest(amount, "EUR", PayerName: name.Length > 0 ? name : null)
			);

			IssuedToken = created.Token;

			if (Created is { } refresh)
			{
				await refresh();
			}
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
		catch (Exception)
		{
			Error = Strings.Get(Strings.CommonGenericError);
		}
	}
}
