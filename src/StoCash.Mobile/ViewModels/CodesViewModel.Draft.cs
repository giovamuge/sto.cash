using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.ViewModels;

/// <summary>The draft the edit sheet holds, and saving it.</summary>
internal sealed partial class CodesViewModel
{
	public PaymentCodeResponse? Editing { get; private set; }

	public string Code { get; set; } = string.Empty;
	public string Title { get; set; } = string.Empty;
	public string Amount { get; set; } = string.Empty;
	public string Currency { get; set; } = "EUR";
	public Guid? AccountId { get; set; }
	public string MaxQuantity { get; set; } = "1";
	public DateTime? ValidUntil { get; set; }
	public string MaxPayments { get; set; } = string.Empty;
	public bool IsActive { get; set; } = true;

	/// <summary>Fills the draft from <paramref name="code"/>, or empties it for a new one.</summary>
	public void Edit(PaymentCodeResponse? code)
	{
		Editing = code;
		Code = code?.Code ?? string.Empty;
		Title = code?.Title ?? string.Empty;
		Amount =
			code?.Amount.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture) ?? "";
		Currency = code?.Currency ?? "EUR";
		AccountId = code?.PayoutAccountId;
		MaxQuantity = $"{code?.MaxQuantity ?? 1}";
		ValidUntil = code?.ValidUntil?.UtcDateTime.Date;
		MaxPayments = code?.MaxPayments is { } max ? $"{max}" : string.Empty;
		IsActive = code?.IsActive ?? true;
	}

	/// <summary>A message key on failure, as the console's form names them.</summary>
	public async Task<string?> SaveAsync()
	{
		var code = Code.Trim().ToUpperInvariant();
		if (code.Length is < 3 or > 20 || !code.All(char.IsAsciiLetterOrDigit) || code == "AVATAR")
		{
			return "codes.errors.code";
		}

		if (Title.Trim() is not { Length: > 0 and <= 140 } title)
		{
			return "codes.errors.title";
		}

		if (AmountParser.Parse(Amount) is not { } amount || amount <= 0)
		{
			return "codes.errors.amount";
		}

		if (!int.TryParse(MaxQuantity, out var quantity) || quantity is < 1 or > 99)
		{
			return "codes.errors.maxQuantity";
		}

		int? maxPayments = null;
		if (MaxPayments.Trim().Length > 0)
		{
			if (!int.TryParse(MaxPayments, out var max) || max < 1)
			{
				return "codes.errors.maxPayments";
			}
			maxPayments = max;
		}

		// The link stops at the end of the chosen day, in UTC, as on the console.
		DateTimeOffset? until = ValidUntil is { } day
			? new DateTimeOffset(day.Date.AddDays(1).AddSeconds(-1), TimeSpan.Zero)
			: null;
		var request = new SavePaymentCodeRequest(
			code,
			title,
			amount,
			Currency.Trim().ToUpperInvariant(),
			AccountId,
			quantity,
			until,
			maxPayments,
			IsActive
		);

		try
		{
			Editing = Editing is { } existing
				? await api.UpdatePaymentCodeAsync(existing.Id, request)
				: await api.CreatePaymentCodeAsync(request);
			return null;
		}
		catch (ApiUnavailableException)
		{
			return "common.unavailableBody";
		}
		catch (ApiException failure) when (failure.Status == System.Net.HttpStatusCode.BadRequest)
		{
			return "codes.errors.taken";
		}
		catch (ApiException)
		{
			return "common.genericError";
		}
	}
}
