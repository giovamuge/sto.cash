using StoCash.Application.Validation;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// The signed-in user's own account: reading it, editing the profile, and the
/// callback URL new payments inherit. Only ever acts on the id it is given, so
/// the caller passes the authenticated principal's, never one from a route.
/// </summary>
public sealed class UserProfileService(UserStore users, TimeProvider timeProvider)
{
	public Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken = default) =>
		users.FindByIdAsync(userId, cancellationToken);

	/// <summary>The URL a payment without its own callback inherits, if the account set one.</summary>
	public async Task<string?> DefaultCallbackUrlAsync(
		Guid userId,
		CancellationToken cancellationToken = default
	) => (await users.FindByIdAsync(userId, cancellationToken))?.DefaultCallbackUrl;

	/// <summary>
	/// A malformed callback URL is the user's typo, not a fault, so it comes
	/// back as <see cref="UpdateProfileStatus.InvalidCallbackUrl"/>.
	/// </summary>
	public async Task<UpdateProfileResult> UpdateAsync(
		Guid userId,
		string? displayName,
		string? defaultCallbackUrl,
		CancellationToken cancellationToken = default
	)
	{
		var user = await users.FindByIdAsync(userId, cancellationToken);
		if (user is null)
		{
			return new UpdateProfileResult(UpdateProfileStatus.NotFound);
		}

		user.Rename(displayName);

		if (Validated.Check(() => user.SetDefaultCallbackUrl(defaultCallbackUrl)) is { } problem)
		{
			return new UpdateProfileResult(UpdateProfileStatus.InvalidCallbackUrl, null, problem);
		}

		await users.UpdateAsync(user, cancellationToken);
		return new UpdateProfileResult(UpdateProfileStatus.Updated, user);
	}

	/// <summary>
	/// Proves the user's own address without the emailed link. For the
	/// development endpoints only, so a scripted run can create requests.
	/// Returns false when there is no such user.
	/// </summary>
	public async Task<bool> MarkEmailVerifiedAsync(
		Guid userId,
		CancellationToken cancellationToken = default
	)
	{
		var user = await users.FindByIdAsync(userId, cancellationToken);
		if (user is null)
		{
			return false;
		}

		if (user.TryVerifyEmail(user.Email, timeProvider.GetUtcNow()))
		{
			await users.UpdateAsync(user, cancellationToken);
		}

		return true;
	}
}

public enum UpdateProfileStatus
{
	Updated,
	NotFound,
	InvalidCallbackUrl,
}

public sealed record UpdateProfileResult(
	UpdateProfileStatus Status,
	User? User = null,
	string? Problem = null
);
