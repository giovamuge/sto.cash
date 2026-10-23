using System.Security.Cryptography;

namespace StoCash.Domain.Profiles;

/// <summary>
/// A six-digit code has a million values, so its hash could be reversed
/// offline in no time whatever the algorithm; the lockout on the profile is
/// what defends it online. PBKDF2 with a per-profile salt still earns its
/// place: it turns a leaked database from "every code in a second" into
/// "every code, one profile at a time, slowly".
/// </summary>
internal static class PasscodeHasher
{
	private const int Iterations = 100_000;
	private const int SaltSize = 16;
	private const int HashSize = 32;

	/// <returns>Salt followed by hash, in one array.</returns>
	internal static byte[] Hash(string passcode)
	{
		var result = new byte[SaltSize + HashSize];
		RandomNumberGenerator.Fill(result.AsSpan(0, SaltSize));
		Derive(passcode, result.AsSpan(0, SaltSize), result.AsSpan(SaltSize));
		return result;
	}

	internal static bool Verify(string passcode, ReadOnlySpan<byte> stored)
	{
		if (stored.Length != SaltSize + HashSize)
		{
			return false;
		}

		Span<byte> candidate = stackalloc byte[HashSize];
		Derive(passcode, stored[..SaltSize], candidate);
		return CryptographicOperations.FixedTimeEquals(candidate, stored[SaltSize..]);
	}

	private static void Derive(string passcode, ReadOnlySpan<byte> salt, Span<byte> destination) =>
		Rfc2898DeriveBytes.Pbkdf2(
			passcode,
			salt,
			destination,
			Iterations,
			HashAlgorithmName.SHA256
		);
}
