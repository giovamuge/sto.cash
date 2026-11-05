namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// Whether a From address is traffic for a sender pattern — the console's
/// matchesSender (web/lib/mailboxes/inbox.ts), a port of the domain's
/// NotificationSource.MatchesSender, tested with the same cases.
///
/// Anchored, not a substring: "@intesasanpaolo.com" must not match
/// "noreply@intesasanpaolo.com.attacker.tld". The pattern is compared with the
/// address's own domain as a whole label, or with the whole address when the
/// pattern names one.
/// </summary>
public static class SenderMatch
{
	public static bool Matches(string pattern, string from)
	{
		var address = from.AsSpan().Trim();
		var wanted = pattern.AsSpan().Trim();
		var at = address.LastIndexOf('@');

		if (address.IsEmpty || wanted.IsEmpty || at < 0)
		{
			return false;
		}

		// A pattern carrying a local part ("service@paypal.com") names one
		// address and matches nothing else.
		var patternAt = wanted.LastIndexOf('@');
		if (patternAt > 0)
		{
			return wanted.Equals(address, StringComparison.OrdinalIgnoreCase);
		}

		return DomainMatches(address[(at + 1)..], patternAt == 0 ? wanted[1..] : wanted);
	}

	/// <summary>
	/// The domain itself, or a subdomain of it, but only at a label boundary.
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
}
