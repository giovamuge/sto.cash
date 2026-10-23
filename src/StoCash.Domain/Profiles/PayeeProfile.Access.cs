using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace StoCash.Domain.Profiles;

/// <summary>
/// The optional security code, and what proves a visitor already typed it.
///
/// A correct code earns a short-lived access token: the expiry, signed with a
/// secret that belongs to this profile alone. Nothing is stored per visitor.
/// Changing or removing the code replaces the secret, which invalidates every
/// token handed out before — the one way to revoke access to a link that has
/// already been shared.
/// </summary>
public sealed partial class PayeeProfile
{
	public const int PasscodeLength = 6;
	public const int MaxFailedAttempts = 5;
	public static readonly TimeSpan Lockout = TimeSpan.FromMinutes(15);

	private const int AccessSecretSize = 32;
	private const int SignatureSize = 16;

	public byte[]? PasscodeHash { get; private set; }
	public byte[] AccessSecret { get; private set; } = [];
	public int FailedAttempts { get; private set; }
	public DateTimeOffset? LockedUntil { get; private set; }

	public bool RequiresPasscode => PasscodeHash is not null;

	/// <summary>Sets, replaces or — with null — removes the code.</summary>
	public void SetPasscode(string? passcode, DateTimeOffset now)
	{
		if (passcode is not null && !IsWellFormedPasscode(passcode))
		{
			throw new ArgumentException(
				$"The code must be {PasscodeLength} digits.",
				nameof(passcode)
			);
		}

		PasscodeHash = passcode is null ? null : PasscodeHasher.Hash(passcode);
		AccessSecret = RandomNumberGenerator.GetBytes(AccessSecretSize);
		FailedAttempts = 0;
		LockedUntil = null;
		UpdatedAt = now;
	}

	/// <summary>
	/// Checks a typed code. Five wrong answers lock the profile for fifteen
	/// minutes regardless of where they came from, so spreading a guessing
	/// run across many addresses buys nothing.
	/// </summary>
	public PasscodeCheck CheckPasscode(string passcode, DateTimeOffset now)
	{
		if (PasscodeHash is null)
		{
			return PasscodeCheck.Accepted;
		}

		if (LockedUntil is { } until && until > now)
		{
			return PasscodeCheck.LockedOut;
		}

		if (IsWellFormedPasscode(passcode) && PasscodeHasher.Verify(passcode, PasscodeHash))
		{
			FailedAttempts = 0;
			LockedUntil = null;
			return PasscodeCheck.Accepted;
		}

		FailedAttempts++;
		if (FailedAttempts >= MaxFailedAttempts)
		{
			FailedAttempts = 0;
			LockedUntil = now + Lockout;
			return PasscodeCheck.LockedOut;
		}

		return PasscodeCheck.Rejected;
	}

	public string IssueAccessToken(DateTimeOffset expiresAt)
	{
		Span<byte> token = stackalloc byte[sizeof(long) + SignatureSize];
		BinaryPrimitives.WriteInt64BigEndian(token, expiresAt.ToUnixTimeSeconds());
		Sign(token[..sizeof(long)], token[sizeof(long)..]);
		return Base64Url.EncodeToString(token);
	}

	public bool HasValidAccess(string? token, DateTimeOffset now)
	{
		if (!RequiresPasscode)
		{
			return true;
		}

		Span<byte> decoded = stackalloc byte[sizeof(long) + SignatureSize];
		if (!TryDecode(token, decoded))
		{
			return false;
		}

		Span<byte> expected = stackalloc byte[SignatureSize];
		Sign(decoded[..sizeof(long)], expected);

		var expiry = DateTimeOffset.FromUnixTimeSeconds(
			BinaryPrimitives.ReadInt64BigEndian(decoded)
		);
		return CryptographicOperations.FixedTimeEquals(expected, decoded[sizeof(long)..])
			&& expiry > now;
	}

	private static bool IsWellFormedPasscode(string passcode) =>
		passcode.Length == PasscodeLength && passcode.All(char.IsAsciiDigit);

	/// <summary>
	/// The slug is signed too, so a token cannot be replayed on another page.
	/// It is ASCII and at most <see cref="ProfileSlug.MaxLength"/> characters
	/// by construction, so the whole payload fits on the stack.
	/// </summary>
	private void Sign(ReadOnlySpan<byte> expiry, Span<byte> destination)
	{
		Span<byte> payload = stackalloc byte[sizeof(long) + ProfileSlug.MaxLength];
		expiry.CopyTo(payload);
		var length = expiry.Length + Encoding.ASCII.GetBytes(Slug, payload[expiry.Length..]);

		Span<byte> mac = stackalloc byte[HMACSHA256.HashSizeInBytes];
		HMACSHA256.HashData(AccessSecret, payload[..length], mac);
		mac[..destination.Length].CopyTo(destination);
	}

	/// <summary>
	/// Fixed length in, fixed length out: anything longer than a token can be
	/// is refused before decoding, since the value comes from a cookie.
	/// </summary>
	private static bool TryDecode(string? token, Span<byte> destination) =>
		token is not null
		&& token.Length == Base64Url.GetEncodedLength(destination.Length)
		&& Base64Url.TryDecodeFromChars(token, destination, out var written)
		&& written == destination.Length;
}
