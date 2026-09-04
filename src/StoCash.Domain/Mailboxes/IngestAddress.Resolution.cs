namespace StoCash.Domain.Mailboxes;

/// <summary>
/// The inbound half: deciding what an address a message was delivered to
/// actually is.
///
/// Split from the derivation in <c>IngestAddress.cs</c> because the two are
/// asymmetric. Deriving is a one-line HMAC over an id StoCash chose; resolving
/// takes a string from the open internet, so it is all rejection rules — and
/// the interesting one is the distinction between an address that was never
/// ours and one that was, under a key that has since been rotated.
///
/// It deliberately does not touch the database. This decides whether a local
/// part is worth looking up at all; the lookup belongs to the layer that owns
/// the mailboxes.
/// </summary>
public static partial class IngestAddress
{
	public static IngestAddressResolution Resolve(
		ReadOnlySpan<char> address,
		ReadOnlySpan<char> expectedDomain
	)
	{
		var at = address.LastIndexOf('@');
		if (at < 0 || expectedDomain.IsEmpty)
		{
			return IngestAddressResolution.Unknown;
		}

		if (!address[(at + 1)..].Equals(expectedDomain, StringComparison.OrdinalIgnoreCase))
		{
			return IngestAddressResolution.Unknown;
		}

		return ResolveLocalPart(address[..at]);
	}

	public static IngestAddressResolution ResolveLocalPart(ReadOnlySpan<char> localPart)
	{
		if (localPart.Length != LocalPartLength)
		{
			return IngestAddressResolution.Unknown;
		}

		if (char.ToLowerInvariant(localPart[0]) != VersionMarker)
		{
			return IngestAddressResolution.Unknown;
		}

		if (!TryReadVersion(localPart.Slice(1, VersionDigits), out var version))
		{
			return IngestAddressResolution.Unknown;
		}

		if (!Base32.IsValid(localPart[PrefixLength..]))
		{
			return IngestAddressResolution.Unknown;
		}

		var normalized = Normalize(localPart);

		return version == CurrentVersion
			? IngestAddressResolution.Resolved(normalized)
			: IngestAddressResolution.Retired(normalized);
	}

	private static string Normalize(ReadOnlySpan<char> localPart)
	{
		Span<char> lowered = stackalloc char[LocalPartLength];
		localPart.ToLowerInvariant(lowered);
		return new string(lowered);
	}

	private static bool TryReadVersion(ReadOnlySpan<char> digits, out int version)
	{
		version = 0;

		foreach (var digit in digits)
		{
			if (!char.IsAsciiDigit(digit))
			{
				return false;
			}

			version = (version * 10) + (digit - '0');
		}

		return true;
	}
}
