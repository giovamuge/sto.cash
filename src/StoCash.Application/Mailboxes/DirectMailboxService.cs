using Microsoft.EntityFrameworkCore;
using StoCash.Application.Abstractions;
using StoCash.Application.Security;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

public enum DirectConnectStatus
{
	Connected,
	AuthenticationFailed,
	Unreachable,

	/// <summary>The host is not known for this address and none was given.</summary>
	HostRequired,

	/// <summary>No encryption key: the credential would have nowhere safe to live.</summary>
	NotConfigured,
}

public sealed record DirectConnectResult(
	DirectConnectStatus Status,
	ConnectedMailbox? Mailbox = null
);

/// <summary>
/// Connecting an inbox directly, with an app password, as the alternative to
/// forwarding. Opt-in and reversible: the login is tested before anything is
/// stored, the password is kept only as ciphertext, and disconnecting deletes
/// it outright.
/// </summary>
public sealed class DirectMailboxService(
	StoCashDbContext dbContext,
	ConnectedMailboxService mailboxes,
	IMailboxConnectionTester tester,
	SecretProtector protector,
	TimeProvider timeProvider
)
{
	public async Task<DirectConnectResult> ConnectAsync(
		Guid ownerUserId,
		string address,
		string password,
		string? host = null,
		int? port = null,
		string? username = null,
		CancellationToken cancellationToken = default
	)
	{
		if (!protector.IsConfigured)
		{
			return new DirectConnectResult(DirectConnectStatus.NotConfigured);
		}

		var resolvedHost = string.IsNullOrWhiteSpace(host)
			? MailProviderPresets.For(address)?.Host
			: host.Trim();
		if (resolvedHost is null)
		{
			return new DirectConnectResult(DirectConnectStatus.HostRequired);
		}

		// Google shows app passwords in groups of four with spaces; they are
		// not part of it.
		var settings = new DirectMailboxSettings(
			resolvedHost,
			port ?? 993,
			true,
			string.IsNullOrWhiteSpace(username) ? address.Trim() : username.Trim(),
			password.Replace(" ", "", StringComparison.Ordinal)
		);

		var test = await tester.TestAsync(settings, cancellationToken);
		if (test != MailboxTestResult.Connected)
		{
			return new DirectConnectResult(
				test == MailboxTestResult.AuthenticationFailed
					? DirectConnectStatus.AuthenticationFailed
					: DirectConnectStatus.Unreachable
			);
		}

		var mailbox = await mailboxes.CreateAsync(
			ownerUserId,
			address,
			FilterFormat.Manual,
			cancellationToken
		);
		mailbox.ConnectDirect(timeProvider.GetUtcNow());

		var existing = await dbContext.MailboxCredentials.SingleOrDefaultAsync(
			credential => credential.MailboxId == mailbox.Id,
			cancellationToken
		);
		if (existing is not null)
		{
			dbContext.MailboxCredentials.Remove(existing);
		}

		dbContext.MailboxCredentials.Add(
			MailboxCredential.Create(
				mailbox.Id,
				settings.Host,
				settings.Port,
				settings.UseSsl,
				settings.Username,
				protector.Protect(settings.Password)
			)
		);

		await dbContext.SaveChangesAsync(cancellationToken);
		return new DirectConnectResult(DirectConnectStatus.Connected, mailbox);
	}

	/// <summary>Deletes the credential. False when the mailbox is not the caller's.</summary>
	public async Task<bool> DisconnectAsync(
		Guid ownerUserId,
		Guid mailboxId,
		CancellationToken cancellationToken = default
	)
	{
		var mailbox = await mailboxes.GetAsync(ownerUserId, mailboxId, cancellationToken);
		if (mailbox is null)
		{
			return false;
		}

		await dbContext
			.MailboxCredentials.Where(credential => credential.MailboxId == mailboxId)
			.ExecuteDeleteAsync(cancellationToken);

		mailbox.DisconnectDirect();
		await dbContext.SaveChangesAsync(cancellationToken);
		return true;
	}
}
