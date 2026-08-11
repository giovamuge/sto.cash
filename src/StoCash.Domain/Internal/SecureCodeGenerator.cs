using System.Security.Cryptography;

namespace StoCash.Domain.Internal;

/// <summary>
/// Shared generator for StoCash's opaque, cryptographically random codes
/// (payment tokens and notification-source verification codes). Both share an
/// alphabet and shape and differ only by prefix, so the randomness and the
/// alphabet choice live in exactly one place.
///
/// The code is built into a stack-allocated buffer and materialized once, so
/// generating one costs a single string allocation with no intermediate array.
/// </summary>
internal static class SecureCodeGenerator
{
	/// <summary>Crockford-style alphabet without ambiguous characters (I, L, O, U).</summary>
	private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

	internal static string Generate(ReadOnlySpan<char> prefix, int length)
	{
		Span<char> buffer = stackalloc char[prefix.Length + length];
		prefix.CopyTo(buffer);
		RandomNumberGenerator.GetItems(Alphabet, buffer[prefix.Length..]);
		return new string(buffer);
	}
}
