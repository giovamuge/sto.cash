namespace StoCash.Domain.Mailboxes;

/// <summary>
/// One message that reached a mailbox's ingest address, as its owner sees it in
/// their sto.cash inbox: who sent it, what it was, and what StoCash did with it.
///
/// Deliberately not a copy of the message. Only a provider message keeps its
/// body — the owner needs the confirmation link in it, and a mail provider's
/// notice carries nothing about anyone's money. A bank notification keeps
/// sender, subject and outcome; its amounts, IBANs and names live only in the
/// payment it settled, as before. Everything expires: the body after a few
/// days, the entry after a few weeks.
///
/// Every text field is capped here, because the message is chosen by whoever
/// can get mail into the address.
/// </summary>
public sealed class InboxEntry
{
	public const int MaxFromLength = 320;
	public const int MaxSubjectLength = 200;
	public const int MaxBodyLength = 20_000;
	public const int MaxOutcomeLength = 40;

	public Guid Id { get; private set; }

	public Guid ConnectedMailboxId { get; private set; }

	public Guid OwnerUserId { get; private set; }

	/// <summary>
	/// Identifies the message across retries: a mailbox poll that fails half
	/// way handles the same messages again, and that must update one entry,
	/// not add a second.
	/// </summary>
	public string MessageKey { get; private set; } = string.Empty;

	public string From { get; private set; } = string.Empty;

	public string? Subject { get; private set; }

	public DateTimeOffset ReceivedAt { get; private set; }

	public InboxEntryKind Kind { get; private set; }

	/// <summary>For a notification, the reconciliation outcome's name.</summary>
	public string? Outcome { get; private set; }

	public Guid? PaymentId { get; private set; }

	/// <summary>
	/// The source whose sender this message matched, or null for a sender the
	/// owner has not configured — which is how a filter catching the wrong mail
	/// shows up in the inbox.
	/// </summary>
	public Guid? NotificationSourceId { get; private set; }

	public string? Body { get; private set; }

	public DateTimeOffset? BodyExpiresAt { get; private set; }

	public DateTimeOffset ExpiresAt { get; private set; }

	private InboxEntry() { }

	public static InboxEntry Record(
		Guid connectedMailboxId,
		Guid ownerUserId,
		string messageKey,
		string from,
		string? subject,
		DateTimeOffset receivedAt,
		DateTimeOffset expiresAt
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(messageKey);

		return new InboxEntry
		{
			Id = Guid.NewGuid(),
			ConnectedMailboxId = connectedMailboxId,
			OwnerUserId = ownerUserId,
			MessageKey = messageKey,
			From = Cap(from, MaxFromLength) ?? string.Empty,
			Subject = Cap(subject, MaxSubjectLength),
			ReceivedAt = receivedAt,
			ExpiresAt = expiresAt,
		};
	}

	/// <summary>
	/// What ingestion made of the message. Replayed on a retry, so it simply
	/// takes the latest word rather than refusing a second one.
	/// </summary>
	public void Classify(
		InboxEntryKind kind,
		string? outcome = null,
		Guid? paymentId = null,
		Guid? notificationSourceId = null
	)
	{
		Kind = kind;
		Outcome = Cap(outcome, MaxOutcomeLength);
		PaymentId = paymentId;
		NotificationSourceId = notificationSourceId;

		if (kind != InboxEntryKind.ProviderMessage)
		{
			Body = null;
			BodyExpiresAt = null;
		}
	}

	/// <summary>
	/// Keeps the body of a provider message until <paramref name="expiresAt"/>.
	/// Refused for any other kind: a bank notification's body is exactly what
	/// this entry exists not to store.
	/// </summary>
	public bool TryKeepBody(string body, DateTimeOffset expiresAt)
	{
		if (Kind != InboxEntryKind.ProviderMessage)
		{
			return false;
		}

		Body = Cap(body, MaxBodyLength);
		BodyExpiresAt = expiresAt < ExpiresAt ? expiresAt : ExpiresAt;
		return true;
	}

	private static string? Cap(string? value, int length) =>
		value is null ? null
		: value.Length <= length ? value
		: value[..length];
}
