using Microsoft.EntityFrameworkCore;
using StoCash.Application.Configuration;
using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Proving an already-created source again, and minting the codes that do it.
///
/// Split from creation because the two answer different questions: creation
/// decides what a source <em>is</em>, while this is the recovery path for a
/// source whose filter was never installed, installed wrongly, or installed
/// after the first probe had already gone out.
/// </summary>
public sealed partial class NotificationSourceService
{
	private const int MaxCodeGenerationAttempts = 5;

	public async Task<NotificationSource?> ResendVerificationAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var source = await dbContext.NotificationSources.SingleOrDefaultAsync(
			candidate => candidate.Id == id && candidate.OwnerUserId == ownerUserId,
			cancellationToken
		);

		if (source is null)
		{
			return null;
		}

		if (deploymentOptions.Value.Mode == DeploymentMode.SelfHosted)
		{
			return source;
		}

		var mailbox = await mailboxes.GetAsync(
			ownerUserId,
			source.ConnectedMailboxId,
			cancellationToken
		);

		if (mailbox is null)
		{
			return source;
		}

		var code = await GenerateUniqueCodeAsync(cancellationToken);
		source.RegenerateVerificationCode(code);
		await dbContext.SaveChangesAsync(cancellationToken);

		await probeSender.SendAsync(mailbox.Address, code, cancellationToken);

		return source;
	}

	private async Task<string> GenerateUniqueCodeAsync(CancellationToken cancellationToken)
	{
		for (var attempt = 0; attempt < MaxCodeGenerationAttempts; attempt++)
		{
			var candidate = VerificationCodeGenerator.Generate();
			var exists = await dbContext.NotificationSources.AnyAsync(
				source => source.VerificationCode == candidate,
				cancellationToken
			);

			if (!exists)
			{
				return candidate;
			}
		}

		throw new InvalidOperationException("Failed to generate a unique verification code.");
	}
}
