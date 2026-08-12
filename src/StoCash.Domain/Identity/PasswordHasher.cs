using System.Security.Cryptography;
using System.Text;

namespace StoCash.Domain.Identity;

/// <summary>
/// Password hashing for user accounts, using PBKDF2-HMAC-SHA512 at the
/// iteration count OWASP currently recommends for that combination — the same
/// parameters ASP.NET Core Identity's own hasher uses.
///
/// PBKDF2 is chosen over Argon2 deliberately: it ships in the box, so it adds
/// no dependency and no native library. Every Argon2 implementation for .NET
/// is a third-party package, and the ones backed by a native binary are
/// exactly the kind of dependency that breaks a Native AOT publish. Being
/// slightly less memory-hard is a fair trade for a hash path that provably
/// cannot break the build target.
///
/// Unlike the bearer credentials in <see cref="CredentialToken"/>, a password
/// is chosen by a human and therefore low-entropy, so here the hash must be
/// deliberately slow.
/// </summary>
public static class PasswordHasher
{
	private const int Iterations = 210_000;
	private const int SaltSize = 16;
	private const int HashSize = 32;

	/// <summary>
	/// Marks the parameter set a stored hash was produced with, so the cost
	/// can be raised later without invalidating everyone's password: an older
	/// version still verifies, and reports that it should be rehashed.
	/// </summary>
	private const string Version = "v1";

	private const char Separator = '.';

	public static string Hash(string password)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(password);

		var salt = RandomNumberGenerator.GetBytes(SaltSize);
		var hash = Derive(password, salt, Iterations);

		return string.Join(
			Separator,
			Version,
			Iterations.ToString(),
			Convert.ToBase64String(salt),
			Convert.ToBase64String(hash)
		);
	}

	/// <summary>
	/// Verifies a password against a stored hash. Returns a result rather than
	/// throwing: a wrong password is the expected outcome of a login attempt,
	/// not an exceptional one. A malformed stored hash is reported as a
	/// failure too — it can only mean corrupted data, and a login endpoint
	/// must not leak the difference.
	/// </summary>
	public static PasswordVerificationResult Verify(string password, string storedHash)
	{
		if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
		{
			return PasswordVerificationResult.Failed;
		}

		var parts = storedHash.Split(Separator);
		if (
			parts.Length != 4
			|| parts[0] != Version
			|| !int.TryParse(parts[1], out var iterations)
			|| iterations <= 0
		)
		{
			return PasswordVerificationResult.Failed;
		}

		byte[] salt;
		byte[] expected;
		try
		{
			salt = Convert.FromBase64String(parts[2]);
			expected = Convert.FromBase64String(parts[3]);
		}
		catch (FormatException)
		{
			return PasswordVerificationResult.Failed;
		}

		if (expected.Length != HashSize)
		{
			return PasswordVerificationResult.Failed;
		}

		var actual = Derive(password, salt, iterations);
		if (!CryptographicOperations.FixedTimeEquals(actual, expected))
		{
			return PasswordVerificationResult.Failed;
		}

		return iterations == Iterations
			? PasswordVerificationResult.Success
			: PasswordVerificationResult.SuccessRehashNeeded;
	}

	private static byte[] Derive(string password, byte[] salt, int iterations) =>
		Rfc2898DeriveBytes.Pbkdf2(
			Encoding.UTF8.GetBytes(password),
			salt,
			iterations,
			HashAlgorithmName.SHA512,
			HashSize
		);
}
