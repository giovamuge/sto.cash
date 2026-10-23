using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using StoCash.Application.Security;

namespace StoCash.Application.Tests;

public class SecretProtectorTests
{
	internal static SecretProtector Configured() =>
		new(
			Options.Create(
				new SecurityOptions
				{
					EncryptionKey = Convert.ToBase64String(
						new byte[32]
							.Select((_, i) => (byte)i)
							.ToArray()
					),
				}
			)
		);

	[Fact]
	public void Round_trips_without_the_plaintext_appearing_in_the_ciphertext()
	{
		var protector = Configured();

		var sealedValue = protector.Protect("abcd efgh ijkl mnop");

		Assert.DoesNotContain("abcd", Encoding.UTF8.GetString(sealedValue));
		Assert.Equal("abcd efgh ijkl mnop", protector.Unprotect(sealedValue));
	}

	[Fact]
	public void Two_encryptions_of_the_same_secret_differ()
	{
		var protector = Configured();

		Assert.NotEqual(protector.Protect("same"), protector.Protect("same"));
	}

	[Fact]
	public void A_tampered_value_does_not_decrypt()
	{
		var protector = Configured();
		var sealedValue = protector.Protect("secret");
		sealedValue[^1] ^= 0x01;

		Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(sealedValue));
	}

	[Fact]
	public void Without_a_key_nothing_is_stored_in_the_clear()
	{
		var protector = new SecretProtector(Options.Create(new SecurityOptions()));

		Assert.False(protector.IsConfigured);
		Assert.Throws<InvalidOperationException>(() => protector.Protect("secret"));
	}
}
