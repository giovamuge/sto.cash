using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;

namespace StoCash.Application.Security;

/// <summary>
/// AES-256-GCM for the few secrets StoCash must be able to read back — a
/// mailbox app password has to be replayed to the server, so it cannot be
/// hashed like a user password.
///
/// Layout: version (1) · nonce (12) · tag (16) · ciphertext. The version byte
/// is what lets the key be rotated later without guessing which key a row was
/// written with. A fresh random nonce per value, and the tag, mean a tampered
/// or truncated row fails to decrypt rather than decrypting to garbage.
/// </summary>
public sealed class SecretProtector
{
	private const byte Version = 1;
	private const int NonceSize = 12;
	private const int TagSize = 16;
	private const int HeaderSize = 1 + NonceSize + TagSize;

	private readonly byte[]? _key;

	public SecretProtector(IOptions<SecurityOptions> options)
	{
		var configured = options.Value.EncryptionKey.Trim();
		if (configured.Length == 0)
		{
			return;
		}

		var key = Convert.FromBase64String(configured);
		if (key.Length != 32)
		{
			throw new InvalidOperationException(
				"Security__EncryptionKey must be 32 bytes, base64."
			);
		}

		_key = key;
	}

	public bool IsConfigured => _key is not null;

	public byte[] Protect(string secret)
	{
		var key = RequireKey();
		var plaintext = Encoding.UTF8.GetBytes(secret);
		var output = new byte[HeaderSize + plaintext.Length];
		output[0] = Version;

		var nonce = output.AsSpan(1, NonceSize);
		RandomNumberGenerator.Fill(nonce);

		using var aes = new AesGcm(key, TagSize);
		aes.Encrypt(
			nonce,
			plaintext,
			output.AsSpan(HeaderSize),
			output.AsSpan(1 + NonceSize, TagSize)
		);

		CryptographicOperations.ZeroMemory(plaintext);
		return output;
	}

	public string Unprotect(ReadOnlySpan<byte> protectedValue)
	{
		var key = RequireKey();
		if (protectedValue.Length < HeaderSize || protectedValue[0] != Version)
		{
			throw new CryptographicException("Unrecognised protected value.");
		}

		var ciphertext = protectedValue[HeaderSize..];
		var plaintext = new byte[ciphertext.Length];

		using var aes = new AesGcm(key, TagSize);
		aes.Decrypt(
			protectedValue.Slice(1, NonceSize),
			ciphertext,
			protectedValue.Slice(1 + NonceSize, TagSize),
			plaintext
		);

		try
		{
			return Encoding.UTF8.GetString(plaintext);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plaintext);
		}
	}

	private byte[] RequireKey() =>
		_key
		?? throw new InvalidOperationException(
			"Security__EncryptionKey is not configured; secrets cannot be stored."
		);
}
