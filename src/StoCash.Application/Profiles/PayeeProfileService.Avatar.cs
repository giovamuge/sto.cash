using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Profiles;

namespace StoCash.Application.Profiles;

public enum AvatarStatus
{
	Saved,
	NoProfile,
	Invalid,
}

/// <summary>A picture as served: its bytes, type and when it last changed (for caching).</summary>
public sealed record AvatarImage(byte[] Content, string ContentType, DateTimeOffset UpdatedAt);

/// <summary>
/// The profile picture. The owner sets, replaces and removes it; a visitor
/// sees it exactly when they could see the page — published, and opened with
/// the code when the page has one. A protected page shows nothing, not even
/// its owner's face, until then.
/// </summary>
public sealed partial class PayeeProfileService
{
	public async Task<AvatarStatus> SetAvatarAsync(
		Guid ownerUserId,
		byte[] content,
		CancellationToken cancellationToken = default
	)
	{
		var profile = await GetAsync(ownerUserId, cancellationToken);
		if (profile is null)
		{
			return AvatarStatus.NoProfile;
		}

		var now = timeProvider.GetUtcNow();
		var existing = await dbContext.ProfileAvatars.FindAsync([profile.Id], cancellationToken);
		if (existing is null)
		{
			if (ProfileAvatar.Create(profile.Id, content, now) is not { } created)
			{
				return AvatarStatus.Invalid;
			}
			dbContext.ProfileAvatars.Add(created);
		}
		else if (!existing.Replace(content, now))
		{
			return AvatarStatus.Invalid;
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		return AvatarStatus.Saved;
	}

	/// <summary>False when there was nothing to remove.</summary>
	public async Task<bool> RemoveAvatarAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		var profile = await GetAsync(ownerUserId, cancellationToken);
		if (profile is null)
		{
			return false;
		}

		var removed = await dbContext
			.ProfileAvatars.Where(avatar => avatar.ProfileId == profile.Id)
			.ExecuteDeleteAsync(cancellationToken);
		return removed > 0;
	}

	public async Task<AvatarImage?> GetOwnAvatarAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		var profile = await GetAsync(ownerUserId, cancellationToken);
		return profile is null ? null : await ReadAvatarAsync(profile.Id, cancellationToken);
	}

	public async Task<AvatarImage?> GetPublicAvatarAsync(
		string slug,
		string? accessToken,
		CancellationToken cancellationToken = default
	)
	{
		var profile = await FindPublishedAsync(slug, tracked: false, cancellationToken);
		return profile is null || !profile.HasValidAccess(accessToken, timeProvider.GetUtcNow())
			? null
			: await ReadAvatarAsync(profile.Id, cancellationToken);
	}

	/// <summary>Whether a profile has a picture, without reading its bytes.</summary>
	public Task<bool> HasAvatarAsync(
		Guid profileId,
		CancellationToken cancellationToken = default
	) =>
		dbContext.ProfileAvatars.AnyAsync(
			avatar => avatar.ProfileId == profileId,
			cancellationToken
		);

	private async Task<AvatarImage?> ReadAvatarAsync(
		Guid profileId,
		CancellationToken cancellationToken
	)
	{
		var avatar = await dbContext
			.ProfileAvatars.AsNoTracking()
			.SingleOrDefaultAsync(candidate => candidate.ProfileId == profileId, cancellationToken);
		return avatar is null
			? null
			: new AvatarImage(avatar.Content, avatar.ContentType, avatar.UpdatedAt);
	}
}
