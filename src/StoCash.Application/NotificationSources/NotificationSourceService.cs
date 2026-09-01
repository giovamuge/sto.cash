using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// In Cloud mode, a new source starts Pending and an OTP probe is sent to
/// prove the customer's forwarding filter actually reaches StoCash's mailbox
/// before it is trusted. In SelfHosted mode there is no such untrusted hop —
/// the operator's own IMAP credentials already prove mailbox access — so the
/// source is connected immediately and no probe is sent.
/// </summary>
public sealed class NotificationSourceService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	VerificationProbeSender probeSender,
	IOptions<DeploymentOptions> deploymentOptions
)
{
	private const int MaxCodeGenerationAttempts = 5;

	public async Task<NotificationSource> CreateAsync(
		Guid ownerUserId,
		string displayName,
		string senderPattern,
		FilterFormat filterFormat,
		string mailboxAddress,
		IReadOnlyList<string>? contentKeywords = null,
		string? amountLabel = null,
		string? ibanLabel = null,
		string? debtorLabel = null,
		Guid? payoutAccountId = null,
		CancellationToken cancellationToken = default
	)
	{
		var code = await GenerateUniqueCodeAsync(cancellationToken);
		var now = timeProvider.GetUtcNow();

		// A link to an account the caller does not own would let one customer
		// annotate another's account, so an unowned id is dropped rather than
		// stored — the source itself is still perfectly usable without it.
		var linkedAccountId = await ResolveOwnedAccountAsync(
			ownerUserId,
			payoutAccountId,
			cancellationToken
		);

		var source = NotificationSource.Create(
			ownerUserId,
			displayName,
			senderPattern,
			filterFormat,
			mailboxAddress,
			code,
			now,
			contentKeywords,
			amountLabel,
			ibanLabel,
			debtorLabel,
			linkedAccountId
		);

		var selfHosted = deploymentOptions.Value.Mode == DeploymentMode.SelfHosted;
		if (selfHosted)
		{
			source.TryVerify(code, now);
		}

		dbContext.NotificationSources.Add(source);
		await dbContext.SaveChangesAsync(cancellationToken);

		if (!selfHosted)
		{
			await probeSender.SendAsync(mailboxAddress, code, cancellationToken);
		}

		return source;
	}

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

		var code = await GenerateUniqueCodeAsync(cancellationToken);
		source.RegenerateVerificationCode(code);
		await dbContext.SaveChangesAsync(cancellationToken);

		await probeSender.SendAsync(source.MailboxAddress, code, cancellationToken);

		return source;
	}

	private async Task<Guid?> ResolveOwnedAccountAsync(
		Guid ownerUserId,
		Guid? payoutAccountId,
		CancellationToken cancellationToken
	)
	{
		if (payoutAccountId is not { } id || id == Guid.Empty)
		{
			return null;
		}

		var owned = await dbContext.PayoutAccounts.AnyAsync(
			account => account.Id == id && account.OwnerUserId == ownerUserId,
			cancellationToken
		);

		return owned ? id : null;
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
