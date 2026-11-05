namespace StoCash.Domain.Notifications;

/// <summary>
/// Proving a source works, and recognizing its traffic once it does.
///
/// Split from the state in <c>NotificationSource.cs</c>: how a source is
/// described is configuration the owner types, while what is here decides
/// whether its traffic is recognized and trusted.
/// </summary>
public sealed partial class NotificationSource
{
	/// <summary>
	/// Whether a message's From address is traffic from this source.
	///
	/// Anchored, not a substring. An unanchored Contains made
	/// "@intesasanpaolo.com" match
	/// "noreply@intesasanpaolo.com.attacker.tld" — a domain anybody can
	/// register — so the pattern is compared against the address's own domain
	/// as a whole label, or against the whole address when the pattern names
	/// one.
	///
	/// This is a check, never an identifier: which account a message belongs
	/// to comes from the ingest address it was delivered to
	/// (<see cref="Mailboxes.IngestAddress"/>), and this only picks which of
	/// that account's own sources it is.
	/// </summary>
	public bool MatchesSender(string fromAddress)
	{
		var from = fromAddress.AsSpan().Trim();
		var pattern = SenderPattern.AsSpan().Trim();

		if (from.IsEmpty || pattern.IsEmpty)
		{
			return false;
		}

		var at = from.LastIndexOf('@');
		if (at < 0)
		{
			return false;
		}

		// A pattern carrying a local part ("service@paypal.com") names one
		// address and matches nothing else.
		var patternAt = pattern.LastIndexOf('@');
		if (patternAt > 0)
		{
			return pattern.Equals(from, StringComparison.OrdinalIgnoreCase);
		}

		return DomainMatches(from[(at + 1)..], patternAt == 0 ? pattern[1..] : pattern);
	}

	/// <summary>
	/// The domain itself, or a subdomain of it — a bank really does send from
	/// notifiche.bank.example — but only at a label boundary, so
	/// "notbank.example" and "bank.example.attacker.tld" both miss.
	/// </summary>
	private static bool DomainMatches(ReadOnlySpan<char> domain, ReadOnlySpan<char> pattern)
	{
		if (pattern.IsEmpty)
		{
			return false;
		}

		if (domain.Equals(pattern, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}

		var boundary = domain.Length - pattern.Length - 1;

		return boundary > 0
			&& domain[boundary] == '.'
			&& domain[(boundary + 1)..].Equals(pattern, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>
	/// The mailbox this source is on has been proven: its probe came back, or
	/// there is no untrusted hop to prove. The code is the mailbox's, not the
	/// source's — one probe proves the forwarding every source on it shares.
	/// </summary>
	public bool MarkConnected(DateTimeOffset now)
	{
		if (State == EmailConnectionState.Connected)
		{
			return false;
		}

		State = EmailConnectionState.Connected;
		VerifiedAt = now;
		return true;
	}
}
