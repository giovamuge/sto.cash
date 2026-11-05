using StoCash.Domain.Internal;

namespace StoCash.Domain.Mailboxes;

/// <summary>
/// The forwarding test: a probe StoCash mails to the owner's own address, which
/// comes back only if the owner's filter forwards it to the ingest address.
///
/// The code belongs to the mailbox, not to a bank on it. The probe proves the
/// forwarding, and that is the mailbox's: a mailbox with no bank yet can be
/// proven, and adding a bank to a proven one needs no second test.
///
/// The owner writes their filter by hand, so the probe has to satisfy it. A
/// filter that looks for words ("bonifico in ingresso") is declared here and
/// the probe carries them; one that filters by sender cannot be satisfied by
/// mail from StoCash and carries the [StoCash-Verify] marker as an OR instead.
/// </summary>
public sealed partial class ConnectedMailbox
{
	public const int MaxProbeKeywords = 5;
	public const int MaxProbeKeywordLength = 60;

	/// <summary>The code the latest probe carried. Null until one is sent.</summary>
	public string? VerificationCode { get; private set; }

	/// <summary>
	/// The words the owner's filter looks for, copied into every probe. Empty
	/// when the filter uses the marker instead.
	/// </summary>
	public IReadOnlyList<string> ProbeKeywords { get; private set; } = [];

	/// <summary>Each send mints a fresh code, so a resend is also the retry.</summary>
	public void RegenerateVerificationCode(string verificationCode)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(verificationCode);
		VerificationCode = verificationCode;
	}

	/// <summary>
	/// Whether a probe carrying this code proves the mailbox. A mailbox already
	/// connected stays so; a code that is not the latest proves nothing.
	/// </summary>
	public bool TryVerify(string code, DateTimeOffset now)
	{
		if (State == Notifications.EmailConnectionState.Connected)
		{
			return true;
		}

		if (
			VerificationCode is null
			|| !string.Equals(VerificationCode, code, StringComparison.Ordinal)
		)
		{
			return false;
		}

		MarkConnected(now);
		return true;
	}

	/// <summary>
	/// Replaces the declared words. They end up in mail StoCash sends to an
	/// address the owner typed and nobody has verified, so they are kept to a
	/// few short single-line phrases: enough to satisfy a filter, too little to
	/// carry a message for someone else.
	/// </summary>
	public void SetProbeKeywords(IReadOnlyList<string>? keywords)
	{
		var normalized = TextNormalization.TrimAndDropBlanks(keywords);

		if (normalized.Count > MaxProbeKeywords)
		{
			throw new ArgumentException(
				$"At most {MaxProbeKeywords} phrases are allowed.",
				nameof(keywords)
			);
		}

		foreach (var keyword in normalized)
		{
			if (keyword.Length > MaxProbeKeywordLength || keyword.AsSpan().ContainsAny('\r', '\n'))
			{
				throw new ArgumentException(
					$"Each phrase is one line of at most {MaxProbeKeywordLength} characters.",
					nameof(keywords)
				);
			}
		}

		ProbeKeywords = normalized;
	}
}
