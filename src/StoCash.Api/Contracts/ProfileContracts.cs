using StoCash.Domain.Payouts;
using StoCash.Domain.Profiles;

namespace StoCash.Api.Contracts;

/// <param name="Slug">The link name: sto.cash/{slug}.</param>
/// <param name="PayoutAccountIds">The accounts shown, in display order.</param>
/// <param name="IsPublished">False hides the page without losing its setup.</param>
public sealed record SaveProfileRequest(
	string Slug,
	string DisplayName,
	string? Message,
	IReadOnlyList<Guid> PayoutAccountIds,
	bool IsPublished = true
);

/// <param name="Passcode">Six digits, or null to remove the code.</param>
public sealed record SetPasscodeRequest(string? Passcode);

public sealed record UnlockProfileRequest(string Passcode);

public sealed record UnlockProfileResponse(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record SlugAvailabilityResponse(string Slug, bool Available, string Reason);

/// <summary>The owner's view. The code itself is never returned, only whether one is set.</summary>
public sealed record ProfileResponse(
	string Slug,
	string DisplayName,
	string? Message,
	IReadOnlyList<Guid> PayoutAccountIds,
	bool IsPublished,
	bool RequiresPasscode,
	DateTimeOffset UpdatedAt,
	bool HasAvatar = false
)
{
	public static ProfileResponse FromDomain(PayeeProfile profile, bool hasAvatar = false) =>
		new(
			profile.Slug,
			profile.DisplayName,
			profile.Message,
			profile.PayoutAccountIds,
			profile.IsPublished,
			profile.RequiresPasscode,
			profile.UpdatedAt,
			hasAvatar
		);
}

/// <summary>
/// What a visitor sees once the page is open: a name, a line, and the ways to
/// pay — the same minimal payee block a payment link shows, and nothing that
/// identifies the owner beyond the names on their own accounts.
/// </summary>
public sealed record PublicProfileResponse(
	string Slug,
	string DisplayName,
	string? Message,
	IReadOnlyList<PublicPayeeResponse> Methods,
	bool HasAvatar = false
)
{
	public static PublicProfileResponse FromDomain(
		PayeeProfile profile,
		IReadOnlyList<PayoutAccount> accounts,
		bool hasAvatar = false
	) =>
		new(
			profile.Slug,
			profile.DisplayName,
			profile.Message,
			[.. accounts.Select(PublicPayeeResponse.FromDomain)],
			hasAvatar
		);
}
