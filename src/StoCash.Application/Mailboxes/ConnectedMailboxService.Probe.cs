using Microsoft.EntityFrameworkCore;
using StoCash.Application.Configuration;
using StoCash.Application.Security;
using StoCash.Application.Validation;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Sending the probe that proves a mailbox's forwarding, and the words the
/// owner's hand-written filter looks for.
///
/// The probe is sent when the owner says the filter is in place, never at
/// creation: before that nothing would forward it. Each send mints a fresh
/// code, so this is both the first send and the retry. It needs no bank: the
/// forwarding is the mailbox's, and every bank on it is connected with it.
/// </summary>
public sealed partial class ConnectedMailboxService
{
	/// <summary>Null when the caller owns no mailbox with that id.</summary>
	public async Task<ConnectedMailbox?> SendProbeAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var mailbox = await GetAsync(ownerUserId, id, cancellationToken);

		// SelfHosted and a direct connection have no forwarding hop to prove.
		if (
			mailbox is null
			|| deploymentOptions.Value.Mode == DeploymentMode.SelfHosted
			|| mailbox.Method == MailboxMethod.Direct
		)
		{
			return mailbox;
		}

		var code = await GenerateUniqueCodeAsync(cancellationToken);
		mailbox.RegenerateVerificationCode(code);
		await dbContext.SaveChangesAsync(cancellationToken);

		await probeSender.SendAsync(
			mailbox.Address,
			code,
			mailbox.ProbeKeywords,
			cancellationToken
		);

		return mailbox;
	}

	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<ConnectedMailbox?>> TrySetProbeKeywordsAsync(
		Guid ownerUserId,
		Guid id,
		IReadOnlyList<string>? keywords,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			SetProbeKeywordsAsync(ownerUserId, id, keywords, cancellationToken)
		);

	/// <summary>
	/// Replaces the words the probe carries. Null when the caller owns no
	/// mailbox with that id; ArgumentException when the words break the limits.
	/// </summary>
	public async Task<ConnectedMailbox?> SetProbeKeywordsAsync(
		Guid ownerUserId,
		Guid id,
		IReadOnlyList<string>? keywords,
		CancellationToken cancellationToken = default
	)
	{
		var mailbox = await GetAsync(ownerUserId, id, cancellationToken);
		if (mailbox is null)
		{
			return null;
		}

		mailbox.SetProbeKeywords(keywords);
		await dbContext.SaveChangesAsync(cancellationToken);
		return mailbox;
	}

	private Task<string> GenerateUniqueCodeAsync(CancellationToken cancellationToken) =>
		UniqueCode.GenerateAsync(
			VerificationCodeGenerator.Generate,
			(candidate, ct) =>
				dbContext.ConnectedMailboxes.AnyAsync(
					mailbox => mailbox.VerificationCode == candidate,
					ct
				),
			"verification code",
			cancellationToken
		);
}
