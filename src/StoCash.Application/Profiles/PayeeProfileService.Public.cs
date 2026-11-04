using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payouts;
using StoCash.Domain.Profiles;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Profiles;

/// <summary>
/// What an anonymous visitor to <c>sto.cash/{slug}</c> can do: read the page,
/// or type the code that opens it.
/// </summary>
public sealed partial class PayeeProfileService
{
	/// <summary>Long enough to pay, short enough that a forwarded screen goes stale.</summary>
	public static readonly TimeSpan AccessLifetime = TimeSpan.FromHours(2);

	public async Task<PublicProfileLookup> FindPublicAsync(
		string slug,
		string? accessToken,
		CancellationToken cancellationToken = default
	)
	{
		var profile = await FindPublishedAsync(slug, tracked: false, cancellationToken);
		if (profile is null)
		{
			return new PublicProfileLookup(PublicProfileStatus.NotFound);
		}

		if (!profile.HasValidAccess(accessToken, timeProvider.GetUtcNow()))
		{
			return new PublicProfileLookup(PublicProfileStatus.NeedsPasscode);
		}

		var ids = profile.PayoutAccountIds;
		var accounts = await dbContext
			.PayoutAccounts.AsNoTracking()
			.Where(account =>
				account.OwnerUserId == profile.OwnerUserId && ids.Contains(account.Id)
			)
			.ToListAsync(cancellationToken);

		// In the order the owner chose, and without any account deleted since.
		var ordered = new List<PayoutAccount>(accounts.Count);
		foreach (var id in ids)
		{
			var account = accounts.Find(candidate => candidate.Id == id);
			if (account is not null)
			{
				ordered.Add(account);
			}
		}

		return new PublicProfileLookup(PublicProfileStatus.Open, profile, ordered);
	}

	public async Task<UnlockResult> UnlockAsync(
		string slug,
		string passcode,
		CancellationToken cancellationToken = default
	)
	{
		var profile = await FindPublishedAsync(slug, tracked: true, cancellationToken);
		if (profile is null)
		{
			return new UnlockResult(null);
		}

		// Failed attempts and the lockout are state; they must be saved even
		// when the answer is no, or the lockout would never engage — and
		// counted against the current row, or guesses sent in parallel would
		// all read the same count and only one of them would be counted.
		var now = timeProvider.GetUtcNow();
		var check = await dbContext.SaveResolvingConflictsAsync(
			profile,
			() => profile.CheckPasscode(passcode, now),
			cancellationToken
		);

		if (check != PasscodeCheck.Accepted)
		{
			return new UnlockResult(check);
		}

		var expiresAt = now + AccessLifetime;
		return new UnlockResult(check, profile.IssueAccessToken(expiresAt), expiresAt);
	}

	/// <summary>
	/// Tracked only for the one caller that changes what it finds (the passcode
	/// attempt it counts); a visitor who is just looking costs the tracker nothing.
	/// </summary>
	private Task<PayeeProfile?> FindPublishedAsync(
		string slug,
		bool tracked,
		CancellationToken cancellationToken
	)
	{
		var normalized = ProfileSlug.Normalize(slug);
		if (normalized is null)
		{
			return Task.FromResult<PayeeProfile?>(null);
		}

		var profiles = tracked ? dbContext.PayeeProfiles : dbContext.PayeeProfiles.AsNoTracking();
		return profiles.SingleOrDefaultAsync(
			profile => profile.Slug == normalized && profile.IsPublished,
			cancellationToken
		);
	}
}
