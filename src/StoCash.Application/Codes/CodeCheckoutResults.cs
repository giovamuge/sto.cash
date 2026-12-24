using StoCash.Domain.Codes;
using StoCash.Domain.Payments;
using StoCash.Domain.Profiles;

namespace StoCash.Application.Codes;

/// <summary>A published profile's code, as a visitor to its link sees it.</summary>
public sealed record PublicCode(
	PayeeProfile Profile,
	PaymentCode Code,
	CodeAvailability Availability
);

public enum CodeCheckoutStatus
{
	/// <summary>A payment was created, or the one already made for this reference returned.</summary>
	Ready,
	NotFound,
	Unavailable,
	Invalid,

	/// <summary>The code has too many unpaid payments; the owner must look at them first.</summary>
	Busy,
}

public sealed record CodeCheckoutResult(
	CodeCheckoutStatus Status,
	Payment? Payment = null,
	CodeAvailability? Availability = null,
	string? Problem = null
);
