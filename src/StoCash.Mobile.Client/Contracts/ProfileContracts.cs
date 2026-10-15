namespace StoCash.Mobile.Client.Contracts;

public sealed record ProfileResponse(
	string Slug,
	string DisplayName,
	string? Message,
	IReadOnlyList<Guid> PayoutAccountIds,
	bool IsPublished,
	bool RequiresPasscode,
	DateTimeOffset UpdatedAt,
	bool HasAvatar = false
);

public sealed record SaveProfileRequest(
	string Slug,
	string DisplayName,
	string? Message,
	IReadOnlyList<Guid> PayoutAccountIds,
	bool IsPublished = true
);

/// <param name="Passcode">Six digits, or null to remove the code.</param>
public sealed record SetPasscodeRequest(string? Passcode);

public sealed record SlugAvailabilityResponse(string Slug, bool Available, string Reason);
