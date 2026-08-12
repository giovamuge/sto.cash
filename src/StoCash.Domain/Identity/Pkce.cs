using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using StoCash.Domain.Internal;

namespace StoCash.Domain.Identity;

/// <summary>
/// Proof Key for Code Exchange (RFC 7636).
///
/// StoCash is a confidential client and could rely on its client secret alone,
/// but PKCE closes a hole the secret does not: an authorization code
/// intercepted in transit — from a redirect, a browser history, a proxy log —
/// is useless without the verifier, which never leaves this process until it
/// is sent directly to the provider's token endpoint.
/// </summary>
public static class Pkce
{
	/// <summary>
	/// RFC 7636 allows 43–128 characters. 43 of the 32-symbol alphabet is
	/// 215 bits, well past anything worth guessing, and every character of
	/// that alphabet is already URL-unreserved.
	/// </summary>
	private const int VerifierLength = 43;

	public const string ChallengeMethod = "S256";

	public static PkcePair Generate()
	{
		var verifier = SecureCodeGenerator.Generate(string.Empty, VerifierLength);
		return new PkcePair(verifier, Challenge(verifier));
	}

	/// <summary>
	/// BASE64URL(SHA256(verifier)), unpadded, as the spec requires.
	/// </summary>
	public static string Challenge(string verifier)
	{
		Span<byte> utf8 = stackalloc byte[VerifierLength];
		var byteCount = Encoding.UTF8.GetBytes(verifier, utf8);

		Span<byte> digest = stackalloc byte[SHA256.HashSizeInBytes];
		SHA256.HashData(utf8[..byteCount], digest);

		return Base64Url.EncodeToString(digest);
	}
}
