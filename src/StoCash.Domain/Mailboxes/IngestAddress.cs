using System.Security.Cryptography;

namespace StoCash.Domain.Mailboxes;

/// <summary>
/// The per-mailbox address a customer's filter forwards to.
///
/// Nothing is provisioned. A catch-all holds the MX for the ingest domain and
/// the address is a pure function of the mailbox id: a version prefix followed
/// by the first eight bytes of HMACSHA256(serverKey, mailboxId), base32
/// encoded. No mailbox is created when a customer signs up and the mail server
/// is never touched.
///
/// The version prefix is what carries rotation. Rotating the server key stops
/// old addresses validating while leaving them recognisable as ones StoCash
/// issued — see <c>IngestAddress.Resolution.cs</c> for the way back in.
/// </summary>
public static partial class IngestAddress
{
	/// <summary>
	/// Bumped when <c>Ingest:ServerKey</c> is rotated. Two digits, so the
	/// prefix is fixed width and the version can never be confused with the
	/// base32 that follows it — the alphabet contains digits too.
	/// </summary>
	public const int CurrentVersion = 1;

	private const char VersionMarker = 'v';
	private const int VersionDigits = 2;
	private const int PrefixLength = 1 + VersionDigits;

	/// <summary>
	/// Eight bytes of MAC: 64 bits, generous for an address whose real defence
	/// against enumeration is the rate limit on the MX rather than its
	/// entropy. Base32 packs them into 13 characters.
	/// </summary>
	private const int MacBytes = 8;
	private const int MacChars = 13;

	private const int LocalPartLength = PrefixLength + MacChars;

	public static string LocalPartFor(Guid mailboxId, ReadOnlySpan<byte> serverKey)
	{
		if (serverKey.IsEmpty)
		{
			throw new ArgumentException("An ingest server key is required.", nameof(serverKey));
		}

		Span<byte> id = stackalloc byte[16];
		mailboxId.TryWriteBytes(id);

		Span<byte> digest = stackalloc byte[HMACSHA256.HashSizeInBytes];
		HMACSHA256.HashData(serverKey, id, digest);

		Span<char> localPart = stackalloc char[LocalPartLength];
		localPart[0] = VersionMarker;
		WriteVersion(CurrentVersion, localPart.Slice(1, VersionDigits));
		Base32.Encode(digest[..MacBytes], localPart[PrefixLength..]);

		return new string(localPart);
	}

	public static string For(Guid mailboxId, ReadOnlySpan<byte> serverKey, string domain) =>
		$"{LocalPartFor(mailboxId, serverKey)}@{domain}";

	private static void WriteVersion(int version, Span<char> destination)
	{
		for (var index = destination.Length - 1; index >= 0; index--)
		{
			destination[index] = (char)('0' + (version % 10));
			version /= 10;
		}
	}
}
