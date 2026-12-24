namespace StoCash.Domain.Codes;

/// <summary>
/// The code in a payment code link — <c>sto.cash/mario-rossi/CORSO25</c>.
/// Upper-case letters and digits only, like a payment token, so it survives
/// being typed from a poster and is never confused with the slug before it.
/// </summary>
public static class PaymentCodeValue
{
	public const int MinLength = 3;
	public const int MaxLength = 20;

	/// <summary>Trimmed and upper-cased, or null when it cannot be a code.</summary>
	public static string? Normalize(string? value)
	{
		var code = value?.Trim().ToUpperInvariant();
		return code is not null && IsValid(code) ? code : null;
	}

	/// <summary>The profile picture's path, /{slug}/avatar, which a code must not shadow.</summary>
	private const string Reserved = "AVATAR";

	private static bool IsValid(string code)
	{
		if (code.Length is < MinLength or > MaxLength || code == Reserved)
		{
			return false;
		}

		foreach (var character in code)
		{
			if (character is not ((>= 'A' and <= 'Z') or (>= '0' and <= '9')))
			{
				return false;
			}
		}

		return true;
	}
}
