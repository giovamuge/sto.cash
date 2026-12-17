namespace StoCash.Domain.Payments;

/// <summary>
/// The Idempotency-Key an integrator sent when creating this payment, and a
/// digest of what it asked for. A retry with the same key and the same request
/// gets this payment back instead of a second one; the same key with a
/// different request is a mistake worth refusing, not a new payment.
/// </summary>
public sealed partial class Payment
{
	public const int IdempotencyKeyMaxLength = 255;

	public string? IdempotencyKey { get; private set; }

	/// <summary>A digest of the request the key was first used with.</summary>
	public string? IdempotencyFingerprint { get; private set; }

	public void RecordIdempotency(string key, string fingerprint)
	{
		if (
			string.IsNullOrWhiteSpace(key)
			|| key.Length > IdempotencyKeyMaxLength
			|| key.Any(char.IsControl)
		)
		{
			throw new ArgumentException(
				$"An Idempotency-Key is 1 to {IdempotencyKeyMaxLength} printable characters.",
				nameof(key)
			);
		}

		ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);
		IdempotencyKey = key;
		IdempotencyFingerprint = fingerprint;
	}

	/// <summary>Whether a retry carrying this key asked for the same thing.</summary>
	public bool IsSameRequest(string fingerprint) =>
		string.Equals(IdempotencyFingerprint, fingerprint, StringComparison.Ordinal);
}
