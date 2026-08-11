namespace StoCash.Domain.Mailboxes;

/// <summary>
/// Tracks how far the IMAP receiver has gotten through one folder: a single
/// row per folder holding only the last processed UID (never \Seen, never a
/// raw message id/content) — nothing else needs to be persisted to resume
/// polling correctly.
/// </summary>
public sealed class MailboxCheckpoint
{
	public Guid Id { get; private set; }
	public string Folder { get; private set; } = string.Empty;
	public uint UidValidity { get; private set; }
	public uint LastProcessedUid { get; private set; }
	public DateTimeOffset UpdatedAt { get; private set; }

	private MailboxCheckpoint() { }

	public static MailboxCheckpoint Create(
		string folder,
		uint uidValidity,
		uint lastProcessedUid,
		DateTimeOffset now
	)
	{
		if (string.IsNullOrWhiteSpace(folder))
		{
			throw new ArgumentException("Folder is required.", nameof(folder));
		}

		return new MailboxCheckpoint
		{
			Id = Guid.NewGuid(),
			Folder = folder,
			UidValidity = uidValidity,
			LastProcessedUid = lastProcessedUid,
			UpdatedAt = now,
		};
	}

	/// <summary>
	/// Moves the checkpoint forward. A no-op if uid isn't actually newer
	/// (defensive; UIDs are processed in ascending order).
	/// </summary>
	public void Advance(uint uid, DateTimeOffset now)
	{
		if (uid <= LastProcessedUid)
		{
			return;
		}

		LastProcessedUid = uid;
		UpdatedAt = now;
	}

	/// <summary>
	/// The server reassigned UIDs for this folder (UidValidity changed) — old
	/// UIDs are no longer comparable, so restart from a fresh baseline.
	/// </summary>
	public void Reset(uint uidValidity, uint lastProcessedUid, DateTimeOffset now)
	{
		UidValidity = uidValidity;
		LastProcessedUid = lastProcessedUid;
		UpdatedAt = now;
	}
}
