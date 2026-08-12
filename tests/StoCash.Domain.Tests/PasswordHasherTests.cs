using System.Security.Cryptography;
using System.Text;

namespace StoCash.Domain.Tests;

public class PasswordHasherTests
{
	private const string Password = "correct horse battery staple";

	[Fact]
	public void Verify_AcceptsTheOriginalPassword()
	{
		var hash = PasswordHasher.Hash(Password);

		Assert.Equal(PasswordVerificationResult.Success, PasswordHasher.Verify(Password, hash));
	}

	[Fact]
	public void Verify_RejectsAWrongPassword()
	{
		var hash = PasswordHasher.Hash(Password);

		Assert.Equal(
			PasswordVerificationResult.Failed,
			PasswordHasher.Verify("Correct horse battery staple", hash)
		);
	}

	[Fact]
	public void Hash_SaltsEachCallSeparately()
	{
		var first = PasswordHasher.Hash(Password);
		var second = PasswordHasher.Hash(Password);

		Assert.NotEqual(first, second);
		Assert.Equal(PasswordVerificationResult.Success, PasswordHasher.Verify(Password, second));
	}

	[Fact]
	public void Hash_RejectsABlankPassword()
	{
		Assert.Throws<ArgumentException>(() => PasswordHasher.Hash("   "));
	}

	/// <summary>
	/// A stored hash produced with a lower iteration count must still verify,
	/// and must say so — that is the whole point of the version marker, and
	/// the only thing that makes raising the cost possible later without
	/// locking everyone out.
	/// </summary>
	[Fact]
	public void Verify_AcceptsAnOlderIterationCountAndAsksForARehash()
	{
		var legacy = LegacyHash(Password, iterations: 1_000);

		Assert.Equal(
			PasswordVerificationResult.SuccessRehashNeeded,
			PasswordHasher.Verify(Password, legacy)
		);
	}

	[Fact]
	public void Verify_RejectsAnOlderIterationCountWithTheWrongPassword()
	{
		var legacy = LegacyHash(Password, iterations: 1_000);

		Assert.Equal(PasswordVerificationResult.Failed, PasswordHasher.Verify("wrong", legacy));
	}

	[Theory]
	[InlineData("")]
	[InlineData("not-a-hash")]
	[InlineData("v1.210000.notbase64!.alsonot!")]
	[InlineData("v2.210000.c2FsdHNhbHRzYWx0c2Ex.aGFzaA==")]
	[InlineData("v1.zero.c2FsdHNhbHRzYWx0c2Ex.aGFzaA==")]
	public void Verify_TreatsAMalformedStoredHashAsAFailure(string storedHash)
	{
		Assert.Equal(
			PasswordVerificationResult.Failed,
			PasswordHasher.Verify(Password, storedHash)
		);
	}

	/// <summary>
	/// Rebuilds the stored format by hand at a different cost, since the
	/// public API only ever produces the current one.
	/// </summary>
	private static string LegacyHash(string password, int iterations)
	{
		var salt = RandomNumberGenerator.GetBytes(16);
		var hash = Rfc2898DeriveBytes.Pbkdf2(
			Encoding.UTF8.GetBytes(password),
			salt,
			iterations,
			HashAlgorithmName.SHA512,
			32
		);

		return $"v1.{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
	}
}
