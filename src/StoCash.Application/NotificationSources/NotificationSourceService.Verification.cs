using Microsoft.EntityFrameworkCore;
using StoCash.Application.Configuration;
using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Sending the probe that proves a source's filter works, and minting the
/// codes it carries.
///
/// Split from creation because the two happen at different moments, and the
/// gap between them is the whole point. Creating a source is step one; the
/// user then has to be shown the generated filter and import it into their own
/// mailbox. Only after that can a probe come back. Sending it at creation —
/// which is what this used to do — guaranteed it was never forwarded, so
/// verification could not succeed on the default path at all.
///
/// Each send mints a fresh code, so this is both the first send and the
/// recovery path for a filter that turned out to be wrong.
/// </summary>
public sealed partial class NotificationSourceService
{
	private const int MaxCodeGenerationAttempts = 5;

	/// <summary>
	/// "I have installed the filter — send the probe." Returns the source, or
	/// null when the caller does not own one with that id.
	/// </summary>
	public async Task<NotificationSource?> SendProbeAsync(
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
