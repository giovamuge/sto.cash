namespace StoCash.Domain.Identity;

/// <summary>
/// Normalization for the email addresses StoCash uses as account identity.
///
/// Validation is deliberately shallow: an address either routes or it does
/// not, and only sending to it proves which. Pattern-matching RFC 5322 in a
/// regex rejects real addresses and accepts unreachable ones, so this checks
/// only the shape that would make an address unusable as a key, and leaves
/// proof of delivery to the verification email.
/// </summary>
public static class EmailAddress
{
	/// <summary>
	/// Lower-cased and trimmed, so an address is one identity regardless of
	/// how it was typed. Note this normalizes the local part too, which is
	/// technically case-sensitive per RFC 5321 but is treated
	/// case-insensitively by every mail provider in practice — and treating
	/// them as distinct accounts would be a security trap, not a feature.
	/// </summary>
	public static string Normalize(string email, string parameterName)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(email, parameterName);

		var normalized = Canonical(email);
		if (!IsPlausible(normalized))
		{
			throw new ArgumentException($"'{email}' is not a usable email address.", parameterName);
		}

		return normalized;
	}

	/// <summary>
	/// The same canonical form without the plausibility check, for looking an
	/// address up or storing one that was validated elsewhere.
	/// </summary>
	public static string Canonical(string email) => email.Trim().ToLowerInvariant();

	/// <summary>Blank means "not given"; anything else must be usable.</summary>
	public static string? NormalizeOptional(string? email, string parameterName) =>
		string.IsNullOrWhiteSpace(email) ? null : Normalize(email, parameterName);

	private static bool IsPlausible(ReadOnlySpan<char> email)
	{
		var at = email.IndexOf('@');

		// Exactly one '@', with something on each side, and no whitespace.
		return at > 0
			&& at < email.Length - 1
			&& email[(at + 1)..].IndexOf('@') < 0
			&& email.IndexOfAny(" \t\r\n") < 0;
	}
}
