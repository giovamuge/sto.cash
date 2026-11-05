using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StoCash.Email.Inbound;

/// <summary>
/// Proves a pushed message came from StoCash's own relay and that neither its
/// recipient nor its bytes changed on the way.
///
/// The recipient is what attributes a message to an account, so it is signed
/// together with the body rather than trusted as a header: an attacker able to
/// reach the endpoint but not holding the secret can neither invent a message
/// nor re-address a real one to somebody else. The timestamp bounds how long a
/// captured request stays replayable; reconciliation is idempotent, so a replay
/// inside the window changes nothing that was not already changed.
///
/// Signed string: <c>{unix seconds}.{recipient}.{hex sha256 of the body}</c>,
/// HMAC-SHA256 with the relay secret, hex-encoded. The Worker in
/// deploy/cloudflare builds exactly this.
/// </summary>
public static class RelaySignature
{
	public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

	public static string BodyDigest(ReadOnlySpan<byte> sha256) => Convert.ToHexStringLower(sha256);

	public static string Sign(
		string secret,
		string timestamp,
		string recipient,
		string bodyDigest
	) =>
		Convert.ToHexStringLower(
			HMACSHA256.HashData(
				Encoding.UTF8.GetBytes(secret),
				Encoding.UTF8.GetBytes($"{timestamp}.{recipient}.{bodyDigest}")
			)
		);

	/// <summary>
	/// What can be checked before the body is read: every header present and
	/// the timestamp inside the window. <see cref="RelaySignatureCheck.Valid"/>
	/// here only means the message is worth reading; the signature itself
	/// needs the body's digest.
	/// </summary>
	public static RelaySignatureCheck CheckHeaders(
		string? timestamp,
		string? recipient,
		string? signature,
		DateTimeOffset now
	)
	{
		if (
			string.IsNullOrEmpty(timestamp)
			|| string.IsNullOrEmpty(recipient)
			|| string.IsNullOrEmpty(signature)
		)
		{
			return RelaySignatureCheck.Missing;
		}

		if (
			!long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var at)
			|| at > now.ToUnixTimeSeconds() + (long)Tolerance.TotalSeconds
			|| at < now.ToUnixTimeSeconds() - (long)Tolerance.TotalSeconds
		)
		{
			return RelaySignatureCheck.Stale;
		}

		return RelaySignatureCheck.Valid;
	}

	public static RelaySignatureCheck Verify(
		string secret,
		string? timestamp,
		string? recipient,
		string bodyDigest,
		string? signature,
		DateTimeOffset now
	)
	{
		var headers = CheckHeaders(timestamp, recipient, signature, now);
		if (headers != RelaySignatureCheck.Valid)
		{
			return headers;
		}

		var expected = Sign(secret, timestamp!, recipient!, bodyDigest);

		// Constant time over the encoded form: both sides are the same length
		// when valid, and a length mismatch is rejected without comparing.
		return CryptographicOperations.FixedTimeEquals(
			Encoding.ASCII.GetBytes(expected),
			Encoding.ASCII.GetBytes(signature!.ToLowerInvariant())
		)
			? RelaySignatureCheck.Valid
			: RelaySignatureCheck.Invalid;
	}
}

public enum RelaySignatureCheck
{
	Valid,

	/// <summary>A header the signature needs was absent.</summary>
	Missing,

	/// <summary>Outside <see cref="RelaySignature.Tolerance"/>, or unreadable.</summary>
	Stale,

	Invalid,
}
