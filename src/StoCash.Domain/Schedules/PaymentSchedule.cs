using StoCash.Domain.Internal;

namespace StoCash.Domain.Schedules;

/// <summary>
/// A payment asked for again and again — rent, a shared subscription, a
/// monthly fee. The schedule itself is never paid: each occurrence becomes an
/// ordinary <see cref="Payments.Payment"/> with its own token, so March's
/// transfer can never be mistaken for April's, and every rule that applies to
/// a one-off request applies to an instalment unchanged.
///
/// What the occurrences are asked for — amount, payer, account — is copied
/// onto each one when it is generated. Editing the schedule therefore changes
/// the future and never rewrites a request that has already been sent.
/// </summary>
public sealed partial class PaymentSchedule
{
	public Guid Id { get; private set; }
	public Guid OwnerUserId { get; private set; }
	public decimal Amount { get; private set; }
	public string Currency { get; private set; } = string.Empty;
	public string? Description { get; private set; }
	public string? PayerName { get; private set; }
	public string? PayerEmail { get; private set; }
	public Guid? PayoutAccountId { get; private set; }
	public string? ExpectedPayerIban { get; private set; }

	public Frequency Frequency { get; private set; }
	public int Interval { get; private set; }
	public DateOnly FirstDueDate { get; private set; }

	/// <summary>Null runs until cancelled.</summary>
	public int? Occurrences { get; private set; }

	/// <summary>How many occurrences have become payments so far.</summary>
	public int GeneratedCount { get; private set; }

	public ScheduleStatus Status { get; private set; }
	public DateTimeOffset CreatedAt { get; private set; }

	public DateOnly NextDueDate =>
		Recurrence.DueDateOf(FirstDueDate, Frequency, Interval, GeneratedCount);

	private PaymentSchedule() { }

	public static PaymentSchedule Create(
		Guid ownerUserId,
		ScheduleTerms terms,
		Frequency frequency,
		int interval,
		DateOnly firstDueDate,
		int? occurrences,
		DateTimeOffset now
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		if (interval is < 1 or > Recurrence.MaxInterval)
		{
			throw new ArgumentOutOfRangeException(nameof(interval));
		}

		if (occurrences is < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(occurrences));
		}

		var schedule = new PaymentSchedule
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			Frequency = frequency,
			Interval = interval,
			FirstDueDate = firstDueDate,
			Occurrences = occurrences,
			Status = ScheduleStatus.Active,
			CreatedAt = now,
		};

		schedule.ApplyTerms(terms);
		return schedule;
	}

	/// <summary>Changes what future occurrences ask for; sent ones are untouched.</summary>
	public void ApplyTerms(ScheduleTerms terms)
	{
		ArgumentNullException.ThrowIfNull(terms);

		if (terms.Amount <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(terms), "Amount must be positive.");
		}

		if (string.IsNullOrWhiteSpace(terms.Currency))
		{
			throw new ArgumentException("Currency is required.", nameof(terms));
		}

		Amount = terms.Amount;
		Currency = terms.Currency.Trim().ToUpperInvariant();
		Description = TextNormalization.TrimToNull(terms.Description);
		PayerName = TextNormalization.TrimToNull(terms.PayerName);
		PayerEmail = Identity.EmailAddress.NormalizeOptional(terms.PayerEmail, nameof(terms));
		PayoutAccountId = terms.PayoutAccountId;
		ExpectedPayerIban = Payments.Iban.NormalizeOptional(terms.ExpectedPayerIban, nameof(terms));
	}
}
