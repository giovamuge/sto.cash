using System.Text.RegularExpressions;

namespace StoCash.Domain.Payments;

/// <summary>
/// Shape-only IBAN handling (no mod-97 checksum — out of scope for the MVP).
/// Normalizes to uppercase and space-free so a value stored on a
/// <see cref="Payment"/> compares directly against one extracted from a
/// notification, which is normalized the same way by the parser.
/// </summary>
public static partial class Iban
{
	/// <summary>
	/// Normalizes a caller-supplied IBAN, treating blank as "not provided".
	/// Throws when a non-blank value is not a well-formed IBAN.
	/// </summary>
	public static string? NormalizeOptional(string? value, string parameterName)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		var normalized = Normalize(value);
		if (!IsWellFormed(normalized))
		{
			throw new ArgumentException("IBAN has an invalid shape.", parameterName);
		}

		return normalized;
	}

	/// <summary>Uppercase, space-free form. Does not validate.</summary>
	public static string Normalize(string value) => value.Replace(" ", "").ToUpperInvariant();

	public static bool IsWellFormed(string value) => ShapeRegex().IsMatch(value);

	[GeneratedRegex(@"^[A-Z]{2}\d{2}[A-Z0-9]{11,30}$")]
	private static partial Regex ShapeRegex();
}
