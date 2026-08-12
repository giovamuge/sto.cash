using System.Security.Cryptography;
using System.Text;

namespace StoCash.Domain.Webhooks;

/// <summary>
/// Signs a webhook delivery so the receiver can tell a real StoCash call from
/// anyone who has learned the URL. Without this, a webhook that reports "this
/// payment was paid" is a claim any stranger can make.
///
/// The scheme is the one Stripe and GitHub use: HMAC-SHA256 over
/// <c>{timestamp}.{body}</c>, sent as <c>t=&lt;unix&gt;,v1=&lt;hex&gt;</c>. The
/// timestamp is inside the signed material on purpose — signing the body alone
/// would let an old, valid delivery be replayed forever.
/// </summary>
public static class WebhookSignature
{
	public const string HeaderName = "StoCash-Signature";

	/// <summary>
	/// How far a delivery's timestamp may be from the receiver's clock. Wide
	/// enough for ordinary clock skew, short enough that a captured request
	/// stops working quickly.
	/// </summary>
	public static TimeSpan Tolerance { get; } = TimeSpan.FromMinutes(5);

	public static string Create(string secret, string payload, DateTimeOffset timestamp)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(secret);

		var unix = timestamp.ToUnixTimeSeconds();
		return $"t={unix},v1={Compute(secret, unix, payload)}";
	}

	/// <summary>
	/// Verifies a header the way a receiver would. StoCash does not consume
	/// its own webhooks, so this exists to be exercised by tests and to give
	/// integrators a reference implementation that is known to agree with the
	/// sender.
	/// </summary>
	public static bool Verify(string secret, string payload, string header, DateTimeOffset now)
	{
		if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(header))
		{
			return false;
		}

		if (!TryParse(header, out var unix, out var provided))
		{
			return false;
		}

		var age = now - DateTimeOffset.FromUnixTimeSeconds(unix);
		if (age > Tolerance || age < -Tolerance)
		{
			return false;
		}

		var expected = Compute(secret, unix, payload);

		return CryptographicOperations.FixedTimeEquals(
			Encoding.UTF8.GetBytes(expected),
			Encoding.UTF8.GetBytes(provided)
		);
	}

	private static string Compute(string secret, long unixSeconds, string payload)
	{
		var signed = Encoding.UTF8.GetBytes($"{unixSeconds}.{payload}");
		var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed);

		return Convert.ToHexStringLower(digest);
	}

	private static bool TryParse(string header, out long unixSeconds, out string signature)
	{
		unixSeconds = 0;
		signature = string.Empty;

		foreach (var part in header.Split(','))
		{
			var separator = part.IndexOf('=');
			if (separator <= 0)
			{
				continue;
			}

			var key = part[..separator].Trim();
			var value = part[(separator + 1)..].Trim();

			if (key == "t" && long.TryParse(value, out var parsed))
			{
				unixSeconds = parsed;
			}
			else if (key == "v1")
			{
				signature = value;
			}
		}

		return unixSeconds > 0 && signature.Length > 0;
	}
}
