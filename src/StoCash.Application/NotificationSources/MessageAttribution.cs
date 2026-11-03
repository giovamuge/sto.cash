using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Whose message this is, decided by the address it was delivered to rather
/// than by anything inside it.
/// </summary>
public enum MessageAttributionStatus
{
	/// <summary>
	/// No recipient, an address StoCash never issued, one issued under a
	/// rotated key, or one no mailbox claims any more. The message belongs to
	/// nobody and must not reach reconciliation.
	/// </summary>
	Unattributable,

	/// <summary>Delivered to a live ingest address, whose owner is known.</summary>
	Attributed,

	/// <summary>
	/// SelfHosted: the operator owns the ingestion mailbox outright, so there
	/// is no envelope hop to attribute and every configured source is in
	/// scope. Ownership comes from the matched source, as it always did.
	/// </summary>
	NotRequired,
}

/// <summary>
/// The verdict plus the sources it puts in scope. A struct: one is produced
/// per inbound message and it holds nothing it needs to own.
/// </summary>
public readonly record struct MessageAttribution(
	MessageAttributionStatus Status,
	Guid? OwnerUserId,
	Guid? ConnectedMailboxId,
	IReadOnlyList<NotificationSource> Sources
)
{
	public static MessageAttribution Unattributable { get; } =
		new(MessageAttributionStatus.Unattributable, null, null, []);

	/// <summary>Whether the message may go any further at all.</summary>
	public bool IsUsable => Status != MessageAttributionStatus.Unattributable;

	/// <summary>
	/// Whether a configured bank on this mailbox writes from that address: the
	/// mail worth the expensive work (downloading it in full, reading its
	/// PDFs). Anything else is still recorded, but read no further than its
	/// headers.
	/// </summary>
	public bool IsFromSource(string? from)
	{
		if (string.IsNullOrEmpty(from))
		{
			return false;
		}

		for (var index = 0; index < Sources.Count; index++)
		{
			if (Sources[index].MatchesSender(from))
			{
				return true;
			}
		}

		return false;
	}
}
