namespace StoCash.Application.Profiles;

/// <summary>Everything the owner edits about their public profile, at once.</summary>
public sealed record ProfileDraft(
	string Slug,
	string DisplayName,
	string? Message,
	IReadOnlyList<Guid> PayoutAccountIds,
	bool IsPublished
);
