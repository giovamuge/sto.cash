using System.Security.Cryptography;
using System.Text;

namespace StoCash.Domain.Identity;

/// <summary>
/// An external sign-in started by the phone app, finished and waiting to be
/// collected. The provider sends the browser back to the web console, which
/// cannot hand the app a session through a <c>stocash://</c> link: on Android
/// another app can register that scheme and read it. So the link carries a
/// one-time code, and only the app that started the flow — holding the
/// verifier whose S256 challenge it sent at the start (RFC 7636, as RFC 8252
/// prescribes for native apps) — can trade it for a session.
/// </summary>
public sealed class AppSignInHandoff
{
	/// <summary>The length of a verifier and of its S256 challenge: 32 bytes, base64url.</summary>
	public const int ChallengeLength = 43;

	public Guid Id { get; private set; }
	public Guid UserId { get; private set; }
	public string CodeHash { get; private set; } = string.Empty;
	public string Challenge { get; private set; } = string.Empty;
	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }
	public DateTimeOffset? ConsumedAt { get; private set; }

	private AppSignInHandoff() { }

	/// <summary>
	/// A challenge or verifier as the app sends it: exactly 43 characters of
	/// the base64url alphabet. Checked before anything is hashed, so a hostile
	/// value is refused rather than processed.
	/// </summary>
	public static bool IsWellFormed(string? value) =>
		value is { Length: ChallengeLength }
		&& value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

	public static IssuedAppSignInHandoff Issue(
		Guid userId,
		string challenge,
		DateTimeOffset now,
		TimeSpan lifetime
	)
	{
		if (!IsWellFormed(challenge))
		{
			throw new ArgumentException("Not an S256 challenge.", nameof(challenge));
		}

		var code = CredentialToken.Generate(CredentialToken.AppHandoffPrefix);
		var handoff = new AppSignInHandoff
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			CodeHash = CredentialToken.Hash(code),
			Challenge = challenge,
			CreatedAt = now,
			ExpiresAt = now + lifetime,
		};

		return new IssuedAppSignInHandoff(handoff, code);
	}

	/// <summary>Whether this verifier is the one the challenge was made from.</summary>
	public bool IsProvenBy(string verifier) =>
		IsWellFormed(verifier)
		&& CryptographicOperations.FixedTimeEquals(
			Encoding.ASCII.GetBytes(Pkce.Challenge(verifier)),
			Encoding.ASCII.GetBytes(Challenge)
		);

	/// <summary>Spends the code: once, and only before it expires.</summary>
	public bool TryConsume(DateTimeOffset now)
	{
		if (ConsumedAt is not null || now >= ExpiresAt)
		{
			return false;
		}

		ConsumedAt = now;
		return true;
	}

	/// <summary>Rebuilds a handoff from stored columns. See <see cref="User.Rehydrate"/>.</summary>
	public static AppSignInHandoff Rehydrate(
		Guid id,
		Guid userId,
		string codeHash,
		string challenge,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt,
		DateTimeOffset? consumedAt
	) =>
		new()
		{
			Id = id,
			UserId = userId,
			CodeHash = codeHash,
			Challenge = challenge,
			CreatedAt = createdAt,
			ExpiresAt = expiresAt,
			ConsumedAt = consumedAt,
		};
}

/// <param name="Code">The clear-text code, only ever handed to the redirect.</param>
public readonly record struct IssuedAppSignInHandoff(AppSignInHandoff Handoff, string Code);
