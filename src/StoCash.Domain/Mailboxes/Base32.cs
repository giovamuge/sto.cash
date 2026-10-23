namespace StoCash.Domain.Mailboxes;

/// <summary>
/// Crockford-style base32, lowercase and without the ambiguous characters
/// (i, l, o, u). The output travels as the local part of an email address that
/// people read aloud, retype and paste out of a Gmail settings field, so the
/// alphabet is chosen for that rather than for interoperability with RFC 4648.
///
/// Encoding only. Nothing ever needs to decode one: the address is matched by
/// an indexed lookup on the stored local part, not by inverting it.
/// </summary>
internal static class Base32
{
	private const string Alphabet = "0123456789abcdefghjkmnpqrstvwxyz";

	/// <summary>Characters needed for a given number of bytes, unpadded.</summary>
	internal static int EncodedLength(int byteCount) => ((byteCount * 8) + 4) / 5;

	internal static void Encode(ReadOnlySpan<byte> bytes, Span<char> destination)
	{
		var buffer = 0;
		var bits = 0;
		var index = 0;

		foreach (var value in bytes)
		{
			buffer = (buffer << 8) | value;
			bits += 8;

			while (bits >= 5)
			{
				bits -= 5;
				destination[index++] = Alphabet[(buffer >> bits) & 31];
			}
		}

		if (bits > 0)
		{
			destination[index] = Alphabet[(buffer << (5 - bits)) & 31];
		}
	}

	/// <summary>
	/// Whether every character belongs to the alphabet, accepting either case:
	/// an address that came back through a mail server may have been
	/// case-folded on the way, and the local part is ours, so we define it as
	/// case-insensitive rather than reject a message over it.
	/// </summary>
	internal static bool IsValid(ReadOnlySpan<char> value)
	{
		foreach (var character in value)
		{
			if (!Alphabet.Contains(char.ToLowerInvariant(character)))
			{
				return false;
			}
		}

		return true;
	}
}
