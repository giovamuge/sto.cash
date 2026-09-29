using StoCash.Domain.Payouts;
using StoCash.Domain.Profiles;

namespace StoCash.Application.Profiles;

public enum SaveProfileStatus
{
	Saved,
	SlugTaken,

	/// <summary>An account id the caller does not own, or none at all.</summary>
	InvalidAccounts,
	Invalid,
}

public sealed record SaveProfileResult(SaveProfileStatus Status, PayeeProfile? Profile = null);

public enum SlugAvailability
{
	Available,
	Taken,
	Invalid,
}

public enum PublicProfileStatus
{
	Open,
	NeedsPasscode,
	NotFound,
}

/// <summary>
/// What a visitor may see. <see cref="Accounts"/> is empty unless the status
/// is <see cref="PublicProfileStatus.Open"/>: a profile behind a code does not
/// even disclose its owner's name until the code is typed.
/// </summary>
public sealed record PublicProfileLookup(
	PublicProfileStatus Status,
	PayeeProfile? Profile = null,
	IReadOnlyList<PayoutAccount>? Accounts = null
);

public sealed record UnlockResult(
	PasscodeCheck? Check,
	string? AccessToken = null,
	DateTimeOffset? ExpiresAt = null
)
{
	/// <summary>No such profile — kept apart from a wrong code, which it is not.</summary>
	public bool NotFound => Check is null;
}
