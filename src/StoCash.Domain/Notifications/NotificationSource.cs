using StoCash.Domain.Internal;

namespace StoCash.Domain.Notifications;

/// <summary>
/// A payment provider whose notification emails StoCash is configured to
/// ingest: how to recognize its messages (sender pattern, content keywords),
/// which filter format the user's mailbox needs, and optional per-provider
/// labels telling the parser where the interesting fields live.
///
/// Verification and sender matching live in
/// <c>NotificationSource.Verification.cs</c>; this file is the state and how
/// it is created.
/// </summary>
public sealed partial class NotificationSource
{
	public Guid Id { get; private set; }

	/// <summary>
	/// The account that configured this source. It is not what attributes an
	/// incoming message to a customer — the ingest address the message was
	/// delivered to is (see <see cref="Mailboxes.IngestAddress"/>) — but it is
	/// what scopes the search for a matching source to that customer's own.
	/// </summary>
	public Guid OwnerUserId { get; private set; }

	/// <summary>
	/// The connected mailbox this source's notifications arrive through.
	/// Required: a source with no mailbox has no ingest address, so nothing
	/// arriving could ever be attributed to it.
	/// </summary>
	public Guid ConnectedMailboxId { get; private set; }

	/// <summary>
	/// Which payout account this sender reports on — the bank whose
	/// notifications these are, tied to the IBAN the money actually lands in.
	///
	/// Nullable because the two are configured independently: a source may be
	/// registered before any account exists, and one registered earlier has no
	/// link at all. Nothing in reconciliation reads it — matching is still by
	/// <see cref="SenderPattern"/> and owner — so an absent link costs
	/// correctness nothing. It exists so the owner can see, per account,
	/// whether the mail that confirms it is actually being watched.
	/// </summary>
	public Guid? PayoutAccountId { get; private set; }

	public string DisplayName { get; private set; } = string.Empty;
	public string SenderPattern { get; private set; } = string.Empty;
	public IReadOnlyList<string> ContentKeywords { get; private set; } = [];
	public FilterFormat FilterFormat { get; private set; }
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

	/// <summary>
	/// When a message from this source's own sender first came through.
	///
	/// The probe proves the forwarding and the filter's marker half; only the
	/// bank's own traffic proves the sender half. Until this is set the owner
	/// is told the source is still waiting for its first notification, rather
	/// than shown a verification that never covered it. Only the first arrival
	/// is kept, and it outlives the inbox's retention.
	/// </summary>
	public DateTimeOffset? FirstNotificationAt { get; private set; }

	private NotificationSource() { }

	public static NotificationSource Create(
		Guid ownerUserId,
		Guid connectedMailboxId,
		string displayName,
		string senderPattern,
		FilterFormat filterFormat,
		string verificationCode,
		DateTimeOffset now,
		IReadOnlyList<string>? contentKeywords = null,
		string? amountLabel = null,
		string? ibanLabel = null,
		string? debtorLabel = null,
		Guid? payoutAccountId = null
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

		if (connectedMailboxId == Guid.Empty)
		{
			throw new ArgumentException(
				"A connected mailbox is required.",
				nameof(connectedMailboxId)
			);
		}

		if (string.IsNullOrWhiteSpace(verificationCode))
		{
			throw new ArgumentException("Verification code is required.", nameof(verificationCode));
		}

		return new NotificationSource
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			ConnectedMailboxId = connectedMailboxId,
			PayoutAccountId = payoutAccountId == Guid.Empty ? null : payoutAccountId,
			DisplayName = displayName,
			SenderPattern = senderPattern,
			ContentKeywords = TextNormalization.TrimAndDropBlanks(contentKeywords),
			FilterFormat = filterFormat,
			State = EmailConnectionState.Pending,
			VerificationCode = verificationCode,
			CreatedAt = now,
			AmountLabel = TextNormalization.TrimToNull(amountLabel),
			IbanLabel = TextNormalization.TrimToNull(ibanLabel),
			DebtorLabel = TextNormalization.TrimToNull(debtorLabel),
		};
	}
}
