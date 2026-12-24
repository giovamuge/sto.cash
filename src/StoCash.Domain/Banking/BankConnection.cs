using StoCash.Domain.Payments;

namespace StoCash.Domain.Banking;

/// <summary>
/// One bank account whose transactions StoCash may read, through a PSD2
/// consent the owner gave on the bank's own screen (Enable Banking, account
/// information only: nothing here can move money). One consent can cover
/// several accounts; they share <see cref="ConsentId"/> and its session.
///
/// The session that reads the account is stored only as ciphertext
/// (<see cref="ProtectedSession"/>), never logged or returned. A consent that
/// ends — its date passed, or the bank says it is gone — disconnects the
/// account instead of being retried: the owner renews it at the bank.
/// </summary>
public sealed class BankConnection
{
	public Guid Id { get; private set; }
	public Guid OwnerUserId { get; private set; }

	/// <summary>Every account the same consent covers shares this.</summary>
	public Guid ConsentId { get; private set; }

	/// <summary>The bank, as Enable Banking names it ("Intesa Sanpaolo").</summary>
	public string Institution { get; private set; } = string.Empty;

	public string Country { get; private set; } = string.Empty;

	/// <summary>Enable Banking's id for the account, valid while the consent is.</summary>
	public string AccountUid { get; private set; } = string.Empty;

	public string? Iban { get; private set; }
	public string? AccountName { get; private set; }
	public string Currency { get; private set; } = string.Empty;

	/// <summary>The session id, encrypted with SecretProtector.</summary>
	public byte[] ProtectedSession { get; private set; } = [];

	public DateTimeOffset ConnectedAt { get; private set; }
	public DateTimeOffset ValidUntil { get; private set; }
	public DateTimeOffset? LastSyncedAt { get; private set; }
	public DateTimeOffset? DisconnectedAt { get; private set; }
	public BankDisconnectReason? DisconnectReason { get; private set; }

	private BankConnection() { }

	public static BankConnection Connect(
		Guid ownerUserId,
		Guid consentId,
		string institution,
		string country,
		string accountUid,
		string? iban,
		string? accountName,
		string currency,
		byte[] protectedSession,
		DateTimeOffset now,
		DateTimeOffset validUntil
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(institution);
		ArgumentException.ThrowIfNullOrWhiteSpace(accountUid);
		ArgumentException.ThrowIfNullOrWhiteSpace(currency);
		if (protectedSession is not { Length: > 0 })
		{
			throw new ArgumentException(
				"The session must be stored encrypted.",
				nameof(protectedSession)
			);
		}

		return new BankConnection
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			ConsentId = consentId,
			Institution = institution.Trim(),
			Country = country.Trim().ToUpperInvariant(),
			AccountUid = accountUid,
			Iban = string.IsNullOrWhiteSpace(iban) ? null : Payments.Iban.Normalize(iban),
			AccountName = string.IsNullOrWhiteSpace(accountName) ? null : accountName.Trim(),
			Currency = currency.Trim().ToUpperInvariant(),
			ProtectedSession = protectedSession,
			ConnectedAt = now,
			ValidUntil = validUntil,
		};
	}

	public bool IsConnected => DisconnectedAt is null;

	/// <summary>
	/// Whether a read is allowed now. PSD2 allows four unattended reads per
	/// account a day; <paramref name="minInterval"/> keeps a schedule that
	/// runs more often than that from spending them.
	/// </summary>
	public bool IsDueForSync(DateTimeOffset now, TimeSpan minInterval) =>
		IsConnected && (LastSyncedAt is null || now - LastSyncedAt.Value >= minInterval);

	/// <summary>
	/// The first day to read: the last read's (the connection's, the first
	/// time), less <paramref name="lookback"/> — banks book a transfer days
	/// after it arrived. Reading a day twice is harmless: reconciliation is
	/// idempotent, and a settled payment is settled once.
	/// </summary>
	public DateOnly ReadFrom(TimeSpan lookback) =>
		DateOnly.FromDateTime(((LastSyncedAt ?? ConnectedAt) - lookback).UtcDateTime);

	public void RecordSync(DateTimeOffset now) => LastSyncedAt = now;

	/// <returns>Whether it was still connected.</returns>
	public bool Disconnect(DateTimeOffset now, BankDisconnectReason reason)
	{
		if (!IsConnected)
		{
			return false;
		}

		DisconnectedAt = now;
		DisconnectReason = reason;
		ProtectedSession = [];
		return true;
	}
}
