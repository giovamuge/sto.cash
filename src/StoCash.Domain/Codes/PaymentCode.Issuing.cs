namespace StoCash.Domain.Codes;

/// <summary>Turning a visitor's request into a payment: whether, and for how much.</summary>
public sealed partial class PaymentCode
{
	/// <summary>
	/// Payments created from one code and not yet paid, at most. The link is
	/// public, so this is what bounds the rows an anonymous visitor can make
	/// the owner's list carry; paid and expired ones do not count.
	/// </summary>
	public const int MaxPending = 200;

	public CodeAvailability AvailabilityAt(DateTimeOffset now)
	{
		if (!IsActive)
		{
			return CodeAvailability.Inactive;
		}

		if (ValidUntil is { } until && now >= until)
		{
			return CodeAvailability.Expired;
		}

		return MaxPayments is { } max && IssuedCount >= max
			? CodeAvailability.SoldOut
			: CodeAvailability.Available;
	}

	/// <summary>Counts one more payment against the code, if it may still create one.</summary>
	public bool TryIssue(DateTimeOffset now)
	{
		if (AvailabilityAt(now) != CodeAvailability.Available)
		{
			return false;
		}

		IssuedCount++;
		return true;
	}

	/// <summary>The total for <paramref name="quantity"/> units, or null when the code does not allow it.</summary>
	public decimal? AmountFor(int quantity) =>
		quantity >= 1 && quantity <= MaxQuantity ? Amount * quantity : null;
}
