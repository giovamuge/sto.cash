using StoCash.Domain.Schedules;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Asking someone for money — the console's two-step request. One outcome for
/// a one-off (a payment, with its link) and one for a repeating request (a
/// schedule, whose first instalment the API issues at once when it is close).
/// </summary>
internal sealed class RequestViewModel(StoCashApiClient api)
{
	public string Amount { get; set; } = string.Empty;
	public string Currency { get; set; } = "EUR";
	public string Description { get; set; } = string.Empty;

	/// <summary>Null for once.</summary>
	public Frequency? Repeat { get; set; }

	public DateTime? DueDate { get; set; }
	public string Occurrences { get; set; } = string.Empty;
	public string PayerName { get; set; } = string.Empty;
	public string PayerEmail { get; set; } = string.Empty;
	public bool Reminders { get; set; } = true;
	public Guid? AccountId { get; set; }
	public string ExpectedIban { get; set; } = string.Empty;

	public IReadOnlyList<PayoutAccountResponse> Accounts { get; private set; } = [];

	public PaymentResponse? CreatedPayment { get; private set; }
	public ScheduleResponse? CreatedSchedule { get; private set; }

	public decimal? ParsedAmount => AmountParser.Parse(Amount);

	/// <summary>The first step can be left only when it is complete: a repeating request needs its date.</summary>
	public bool FirstStepValid =>
		ParsedAmount is not null && (Repeat is null || DueDate is not null);

	public async Task LoadAsync()
	{
		Accounts = await api.ListPayoutAccountsAsync();
		AccountId ??= (
			Accounts.FirstOrDefault(account => account.IsDefault) ?? Accounts.FirstOrDefault()
		)?.Id;
	}

	/// <summary>A message key on failure, null on success.</summary>
	public async Task<string?> SubmitAsync()
	{
		if (ParsedAmount is not { } amount)
		{
			return "payments.amountPositive";
		}

		var email = Trimmed(PayerEmail);
		if (email is not null && !email.Contains('@', StringComparison.Ordinal))
		{
			return "request.errors.email";
		}

		var due = DueDate is { } date ? DateOnly.FromDateTime(date) : (DateOnly?)null;

		try
		{
			if (Repeat is { } frequency)
			{
				if (due is not { } first)
				{
					return "request.errors.firstDate";
				}

				CreatedSchedule = await api.CreateScheduleAsync(
					new CreateScheduleRequest(
						amount,
						Currency,
						frequency,
						first,
						Occurrences: int.TryParse(Occurrences, out var count) && count > 0
							? count
							: null,
						Description: Trimmed(Description),
						PayerName: Trimmed(PayerName),
						// Without reminders the address has no use, so it is not kept.
						PayerEmail: Reminders ? email : null,
						PayoutAccountId: AccountId,
						ExpectedPayerIban: Trimmed(ExpectedIban)
					)
				);
				return null;
			}

			CreatedPayment = await api.CreatePaymentAsync(
				new CreatePaymentRequest(
					amount,
					Currency,
					Trimmed(ExpectedIban),
					Trimmed(PayerName),
					AccountId,
					Trimmed(Description),
					due,
					email,
					Reminders
				)
			);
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
		catch (ApiException failure) when (failure.IsPlanLimit)
		{
			return "common.planLimit";
		}
		catch (ApiException)
		{
			return "common.genericError";
		}
	}

	private static string? Trimmed(string value) =>
		value.Trim() is { Length: > 0 } text ? text : null;
}
