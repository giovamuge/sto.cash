namespace StoCash.Domain.Codes;

/// <summary>Whether a payment code can create a payment right now, and if not, why.</summary>
public enum CodeAvailability
{
	Available,
	Inactive,
	Expired,
	SoldOut,
}
