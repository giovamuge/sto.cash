using Microsoft.EntityFrameworkCore;
using StoCash.Application.Validation;
using StoCash.Domain.Profiles;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Profiles;

/// <summary>
/// The owner's side of the public profile: choosing the link, what it shows,
/// and whether it asks for a code. What visitors get is in
/// <c>PayeeProfileService.Public.cs</c>.
/// </summary>
public sealed partial class PayeeProfileService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider
)
{
	public Task<PayeeProfile?> GetAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	) =>
		dbContext.PayeeProfiles.SingleOrDefaultAsync(
			profile => profile.OwnerUserId == ownerUserId,
			cancellationToken
		);

	public async Task<SlugAvailability> CheckSlugAsync(
		Guid ownerUserId,
		string slug,
		CancellationToken cancellationToken = default
	)
	{
		var normalized = ProfileSlug.Normalize(slug);
		if (normalized is null)
		{
			return SlugAvailability.Invalid;
		}

		var taken = await dbContext.PayeeProfiles.AnyAsync(
			profile => profile.Slug == normalized && profile.OwnerUserId != ownerUserId,
			cancellationToken
		);

		return taken ? SlugAvailability.Taken : SlugAvailability.Available;
	}

	/// <summary>Creates the profile on first save, edits it afterwards.</summary>
	public async Task<SaveProfileResult> SaveAsync(
		Guid ownerUserId,
		ProfileDraft draft,
		CancellationToken cancellationToken = default
	)
	{
		if (!await OwnsAllAsync(ownerUserId, draft.PayoutAccountIds, cancellationToken))
		{
			return new SaveProfileResult(SaveProfileStatus.InvalidAccounts);
		}

		var availability = await CheckSlugAsync(ownerUserId, draft.Slug, cancellationToken);
		if (availability != SlugAvailability.Available)
		{
			return new SaveProfileResult(
				availability == SlugAvailability.Taken
					? SaveProfileStatus.SlugTaken
					: SaveProfileStatus.Invalid
			);
		}

		var now = timeProvider.GetUtcNow();
		var profile = await GetAsync(ownerUserId, cancellationToken);

		try
		{
			if (profile is null)
			{
				profile = PayeeProfile.Create(
					ownerUserId,
					draft.Slug,
					draft.DisplayName,
					draft.PayoutAccountIds,
					now
				);
				dbContext.PayeeProfiles.Add(profile);
			}

			profile.Update(
				draft.Slug,
				draft.DisplayName,
				draft.Message,
				draft.PayoutAccountIds,
				draft.IsPublished,
				now
			);
		}
		catch (ArgumentException)
		{
			return new SaveProfileResult(SaveProfileStatus.Invalid);
		}

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException)
		{
			// Two owners racing for the same slug: the unique index decides.
			return new SaveProfileResult(SaveProfileStatus.SlugTaken);
		}

		return new SaveProfileResult(SaveProfileStatus.Saved, profile);
	}

	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<bool>> TrySetPasscodeAsync(
		Guid ownerUserId,
		string? passcode,
		CancellationToken cancellationToken = default
	) => Validated.RunAsync(() => SetPasscodeAsync(ownerUserId, passcode, cancellationToken));

	/// <summary>Sets, replaces or removes the code. False when there is no profile yet.</summary>
	public async Task<bool> SetPasscodeAsync(
		Guid ownerUserId,
		string? passcode,
		CancellationToken cancellationToken = default
	)
	{
		var profile = await GetAsync(ownerUserId, cancellationToken);
		if (profile is null)
		{
			return false;
		}

		profile.SetPasscode(passcode, timeProvider.GetUtcNow());
		await dbContext.SaveChangesAsync(cancellationToken);
		return true;
	}

	private async Task<bool> OwnsAllAsync(
		Guid ownerUserId,
		IReadOnlyList<Guid> accountIds,
		CancellationToken cancellationToken
	)
	{
		if (accountIds.Count == 0)
		{
			return false;
		}

		var owned = await dbContext.PayoutAccounts.CountAsync(
			account => account.OwnerUserId == ownerUserId && accountIds.Contains(account.Id),
			cancellationToken
		);

		return owned == accountIds.Distinct().Count();
	}
}
