using StoCash.Domain.Identity;
using StoCash.Domain.Internal;

namespace StoCash.Domain.Mailboxes;

/// <summary>
/// What StoCash holds to read a directly connected Gmail inbox: the OAuth
/// grant the owner gave on Google's own consent screen, never a password.
///
/// The grant is read-only (<c>gmail.readonly</c>) and its refresh token is held
/// only as ciphertext; it is decrypted at the moment of asking Google for an
/// access token and nowhere else, and never logged, returned or persisted in
/// clear. The owner can revoke it from their Google account at any time, and
/// disconnecting here revokes it at Google and deletes it.
///
/// <see cref="WatchFrom"/> is the inbox's history boundary: only mail Google
/// received after it is ever asked for. It starts at the moment of consent, so
/// nothing that arrived before the owner connected is read.
/// </summary>
public sealed class MailboxCredential
{
	public const int MaxConsecutiveFailures = 5;

	public Guid MailboxId { get; private set; }

	/// <summary>The Google account that granted access, for the owner to recognise.</summary>
	public string AccountEmail { get; private set; } = string.Empty;

	public byte[] ProtectedRefreshToken { get; private set; } = [];

	/// <summary>
	/// Gmail's <c>internalDate</c> (Unix milliseconds) of the newest message
	/// already handled — or of the consent, before the first one.
	/// </summary>
	public long WatchFrom { get; private set; }

	public int ConsecutiveFailures { get; private set; }
	public string? LastError { get; private set; }
	public DateTimeOffset? LastPolledAt { get; private set; }

	/// <summary>Polled only while this holds; reconnecting resets it.</summary>
	public bool IsActive => ConsecutiveFailures < MaxConsecutiveFailures;

	private MailboxCredential() { }

	public static MailboxCredential Create(
		Guid mailboxId,
		string accountEmail,
		byte[] protectedRefreshToken,
		DateTimeOffset grantedAt
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(accountEmail);

		if (protectedRefreshToken.Length == 0)
		{
			throw new ArgumentException(
				"A protected refresh token is required.",
				nameof(protectedRefreshToken)
			);
		}

		return new MailboxCredential
		{
			MailboxId = mailboxId,
			AccountEmail = EmailAddress.Canonical(accountEmail),
			ProtectedRefreshToken = protectedRefreshToken,
			WatchFrom = grantedAt.ToUnixTimeMilliseconds(),
		};
	}

	/// <summary>Moves the boundary forward, never back.</summary>
	public void Advance(long internalDate)
	{
		if (internalDate > WatchFrom)
		{
			WatchFrom = internalDate;
		}
	}

	public void RecordSuccess(DateTimeOffset now)
	{
		ConsecutiveFailures = 0;
		LastError = null;
		LastPolledAt = now;
	}

	/// <summary>
	/// The error is a short, credential-free description — "access revoked" —
	/// never the provider's raw reply. Only a refused grant counts towards
	/// pausing: a network blip says nothing about the grant, and must not
	/// switch a working inbox off.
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
