using StoCash.Application.Validation;

namespace StoCash.Application.Profiles;

// The security code that closes a public profile to whoever does not know it.
public sealed partial class PayeeProfileService
{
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
}
