using StoCash.Domain.Internal;

namespace StoCash.Domain.Mailboxes;

/// <summary>
/// What StoCash needs to read a directly connected inbox: where it is, who to
/// log in as, and the app password — held only as ciphertext. Decryption
/// happens at the moment of connecting and nowhere else, and the plaintext is
/// never logged, never returned, never persisted.
///
/// Repeated login failures pause polling instead of retrying for ever: a
/// revoked app password hammered every five minutes is how an account gets
/// locked by its provider.
/// </summary>
public sealed class MailboxCredential
{
	public const int MaxConsecutiveFailures = 5;

	public Guid MailboxId { get; private set; }
	public string Host { get; private set; } = string.Empty;
	public int Port { get; private set; }
	public bool UseSsl { get; private set; }
	public string Username { get; private set; } = string.Empty;
	public byte[] ProtectedPassword { get; private set; } = [];
	public int ConsecutiveFailures { get; private set; }
	public string? LastError { get; private set; }
	public DateTimeOffset? LastPolledAt { get; private set; }

	/// <summary>Polled only while this holds; reconnecting resets it.</summary>
	public bool IsActive => ConsecutiveFailures < MaxConsecutiveFailures;

	private MailboxCredential() { }

	public static MailboxCredential Create(
		Guid mailboxId,
		string host,
		int port,
		bool useSsl,
		string username,
		byte[] protectedPassword
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(host);
		ArgumentException.ThrowIfNullOrWhiteSpace(username);
		ArgumentOutOfRangeException.ThrowIfLessThan(port, 1);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);

		if (protectedPassword.Length == 0)
		{
			throw new ArgumentException(
				"A protected password is required.",
				nameof(protectedPassword)
			);
		}

		return new MailboxCredential
		{
			MailboxId = mailboxId,
			Host = host.Trim().ToLowerInvariant(),
			Port = port,
			UseSsl = useSsl,
			Username = username.Trim(),
			ProtectedPassword = protectedPassword,
		};
	}

	public void RecordSuccess(DateTimeOffset now)
	{
		ConsecutiveFailures = 0;
		LastError = null;
		LastPolledAt = now;
	}

	/// <summary>
	/// The error is a short, credential-free description — "authentication
	/// failed" — never the server's raw reply, which can echo the username.
	/// Only a refused login counts towards pausing: a network blip says
	/// nothing about the password, and must not switch a working inbox off.
	/// </summary>
	public void RecordFailure(string error, bool authentication, DateTimeOffset now)
	{
		if (authentication)
		{
			ConsecutiveFailures++;
		}

		var trimmed = TextNormalization.TrimToNull(error);
		LastError = trimmed?[..Math.Min(trimmed.Length, 200)];
		LastPolledAt = now;
	}
}
