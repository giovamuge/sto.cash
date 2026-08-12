using StoCash.Domain.Internal;

namespace StoCash.Domain.Notifications;

/// <summary>
/// A payment provider whose notification emails StoCash is configured to
/// ingest: how to recognize its messages (sender pattern, content keywords),
/// which filter format the user's mailbox needs, and optional per-provider
/// labels telling the parser where the interesting fields live.
/// </summary>
public sealed class NotificationSource
{
	public Guid Id { get; private set; }

	/// <summary>
	/// The account that configured this source. It is what attributes an
	/// incoming message to a customer: the operational mailbox is shared, so
	/// the matched source is the only thing that says whose notification just
	/// arrived. Tokenless reconciliation depends on it entirely.
	/// </summary>
	public Guid OwnerUserId { get; private set; }

	public string DisplayName { get; private set; } = string.Empty;
	public string SenderPattern { get; private set; } = string.Empty;
	public IReadOnlyList<string> ContentKeywords { get; private set; } = [];
	public FilterFormat FilterFormat { get; private set; }
	public string MailboxAddress { get; private set; } = string.Empty;
	public EmailConnectionState State { get; private set; }
	public string VerificationCode { get; private set; } = string.Empty;

	/// <summary>
	/// Text label preceding the amount in this provider's notifications
	/// (e.g. "Importo" for Fineco, vs. the built-in "Amount"/"Importo" the
	/// parser already tries for everyone). Optional: when unset, the shared
	/// generic extraction handles it — set only when a provider needs a label
	/// the built-in list doesn't already cover.
	/// </summary>
	public string? AmountLabel { get; private set; }

	/// <summary>
	/// Same idea as <see cref="AmountLabel"/>, for the payer IBAN. Usually
	/// unnecessary — the generic IBAN shape match has few false positives.
	/// </summary>
	public string? IbanLabel { get; private set; }

	/// <summary>
	/// Same idea as <see cref="AmountLabel"/>, for the debtor (the party who
	/// sent the money). Optional: the built-in "Ordinante"/"Mittente"
	/// fallback already covers common Italian bank formats.
	/// </summary>
	public string? DebtorLabel { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset? VerifiedAt { get; private set; }

	private NotificationSource() { }

	public static NotificationSource Create(
		Guid ownerUserId,
		string displayName,
		string senderPattern,
		FilterFormat filterFormat,
		string mailboxAddress,
		string verificationCode,
		DateTimeOffset now,
		IReadOnlyList<string>? contentKeywords = null,
		string? amountLabel = null,
		string? ibanLabel = null,
		string? debtorLabel = null
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		if (string.IsNullOrWhiteSpace(displayName))
		{
			throw new ArgumentException("Display name is required.", nameof(displayName));
		}

		if (string.IsNullOrWhiteSpace(senderPattern))
		{
			throw new ArgumentException("Sender pattern is required.", nameof(senderPattern));
		}

		if (string.IsNullOrWhiteSpace(mailboxAddress))
		{
			throw new ArgumentException("Mailbox address is required.", nameof(mailboxAddress));
		}

		if (string.IsNullOrWhiteSpace(verificationCode))
		{
			throw new ArgumentException("Verification code is required.", nameof(verificationCode));
		}

		return new NotificationSource
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			DisplayName = displayName,
			SenderPattern = senderPattern,
			ContentKeywords = TextNormalization.TrimAndDropBlanks(contentKeywords),
			FilterFormat = filterFormat,
			MailboxAddress = mailboxAddress,
			State = EmailConnectionState.Pending,
			VerificationCode = verificationCode,
			CreatedAt = now,
			AmountLabel = TextNormalization.TrimToNull(amountLabel),
			IbanLabel = TextNormalization.TrimToNull(ibanLabel),
			DebtorLabel = TextNormalization.TrimToNull(debtorLabel),
		};
	}

	/// <summary>
	/// Whether a message's From address is traffic from this source — the
	/// same substring match used to build its Gmail/Sieve filter.
	/// </summary>
	public bool MatchesSender(string fromAddress) =>
		!string.IsNullOrEmpty(fromAddress)
		&& fromAddress.Contains(SenderPattern, StringComparison.OrdinalIgnoreCase);

	public bool TryVerify(string code, DateTimeOffset now)
	{
		if (State == EmailConnectionState.Connected)
		{
			return true;
		}

		if (!string.Equals(VerificationCode, code, StringComparison.Ordinal))
		{
			return false;
		}

		State = EmailConnectionState.Connected;
		VerifiedAt = now;
		return true;
	}

	public void RegenerateVerificationCode(string verificationCode)
	{
		if (string.IsNullOrWhiteSpace(verificationCode))
		{
			throw new ArgumentException("Verification code is required.", nameof(verificationCode));
		}

		VerificationCode = verificationCode;
	}
}
