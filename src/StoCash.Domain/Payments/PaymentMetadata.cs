namespace StoCash.Domain.Payments;

/// <summary>
/// An integrator's own key-value labels on a payment — an order id, a
/// customer number — stored as given and echoed in every response and
/// webhook. Labels only: never shown to the payer, never used for matching.
///
/// Bounded the way Stripe bounds its own: few keys, short names, short
/// values, so a payment row stays a payment row.
/// </summary>
public static class PaymentMetadata
{
	public const int MaxKeys = 20;
	public const int MaxKeyLength = 40;
	public const int MaxValueLength = 500;

	/// <summary>
	/// Null when there is nothing to store; otherwise a copy, keys ordered so
	/// the stored form is stable.
	/// </summary>
	/// <exception cref="ArgumentException">A key or value outside the bounds.</exception>
	public static IReadOnlyDictionary<string, string>? Normalize(
		IReadOnlyDictionary<string, string>? metadata,
		string paramName
	)
	{
		if (metadata is null || metadata.Count == 0)
		{
			return null;
		}

		if (metadata.Count > MaxKeys)
		{
			throw new ArgumentException($"Metadata takes at most {MaxKeys} keys.", paramName);
		}

		var normalized = new SortedDictionary<string, string>(StringComparer.Ordinal);
		foreach (var (key, value) in metadata)
		{
			if (!IsKey(key))
			{
				throw new ArgumentException(
					$"A metadata key is 1 to {MaxKeyLength} letters, digits, '_', '-' or '.'.",
					paramName
				);
			}

			if (value is null || value.Length > MaxValueLength || value.Any(char.IsControl))
			{
				throw new ArgumentException(
					$"A metadata value is at most {MaxValueLength} printable characters.",
					paramName
				);
			}

			normalized[key] = value;
		}

		return normalized;
	}

	private static bool IsKey(string? key) =>
		key is { Length: > 0 and <= MaxKeyLength }
		&& key.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.');
}
