using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using StoCash.Domain.Internal;

namespace StoCash.Domain.Identity;

/// <summary>
/// Generation and hashing for the opaque bearer credentials StoCash issues:
/// API keys and user session tokens. Both are high-entropy random strings, so
/// they are stored as a plain SHA-256 digest rather than run through a slow
/// KDF — that is reserved for user-chosen passwords (see
/// <see cref="PasswordHasher"/>).
///
/// This is the same reasoning that lets Stripe and GitHub verify a long-lived
/// key on every single request: with 130 bits of randomness there is nothing
/// to brute-force, so the one-way step only has to be one-way, not slow. A
/// KDF here would cost ~100ms per request for no security gain.
///
/// The leading prefix is deliberate and follows the same convention: it makes
/// a leaked key recognizable to secret scanners, and it tells the
/// authentication path which store to look in without probing both.
/// </summary>
public static class CredentialToken
{
	/// <summary>Secret key identifying an API client (machine-to-machine).</summary>
	public const string ApiKeyPrefix = "sk_";

	/// <summary>
	/// A test-mode API key: still an API key (it starts with
	/// <see cref="ApiKeyPrefix"/>), and plainly not a live one to anyone who
	/// finds it in a log or a repository.
	/// </summary>
	public const string TestApiKeyPrefix = "sk_test_";

	/// <summary>Session token identifying a signed-in user.</summary>
	public const string SessionPrefix = "st_";

	/// <summary>
	/// Single-use token carried by an email verification link. It is a bearer
	/// credential like the others — whoever holds the link can confirm the
	/// account — so it gets the same entropy and the same hashing at rest.
	/// </summary>
	public const string EmailVerificationPrefix = "ev_";

	/// <summary>
	/// Single-use token carried by a password reset link. Whoever holds it
	/// chooses the account's next password, so it is hashed at rest like the
	/// rest and lives for an hour, not a day.
	/// </summary>
	public const string PasswordResetPrefix = "pr_";

	/// <summary>
	/// The <c>state</c> parameter of an external sign-in. It travels through
	/// the browser, so it is stored as a digest like the rest.
	/// </summary>
	public const string OAuthStatePrefix = "oa_";

	/// <summary>
	/// The one-time code that hands an external sign-in back to the phone app.
	/// It travels in a <c>stocash://</c> link another app could see, so it is
	/// worthless without the app's own verifier (<see cref="AppSignInHandoff"/>).
	/// </summary>
	public const string AppHandoffPrefix = "ah_";

	/// <summary>
	/// The single-use state of a bank consent: the bank sends the browser back
	/// with it, and it says which account asked.
	/// </summary>
	public const string BankConsentPrefix = "bc_";

	/// <summary>
	/// Signing secret for an account's webhook deliveries. Unlike the others
	/// this one is stored in clear — see <see cref="User.WebhookSecret"/> —
	/// because StoCash signs with it, and a digest cannot produce an HMAC.
	/// </summary>
	public const string WebhookSecretPrefix = "whsec_";

	/// <summary>
	/// 26 characters of the 32-symbol alphabet: 130 bits of entropy, which is
	/// past the point where guessing is the attacker's best option.
	/// </summary>
	private const int RandomLength = 26;

	/// <summary>
	/// How much of the token is kept in clear text to identify it in a list of
	/// keys ("sk_X7K2…"). Short enough to stay useless to an attacker.
	/// </summary>
	private const int PreviewLength = 7;

	/// <summary>
	/// Longest input still worth hashing. A bearer value longer than this
	/// cannot be one of our tokens, so it is rejected before it can size a
	/// stack buffer.
	/// </summary>
	private const int MaxTokenLength = 64;

	public static string Generate(ReadOnlySpan<char> prefix) =>
		SecureCodeGenerator.Generate(prefix, RandomLength);

	/// <summary>
	/// Hashes a presented credential for lookup. Returns false rather than
	/// throwing when the input cannot be one of our tokens: an unparseable
	/// Authorization header is routine traffic, not a fault.
	/// </summary>
	public static bool TryHash(ReadOnlySpan<char> token, [NotNullWhen(true)] out string? hash)
	{
		if (token.Length is 0 or > MaxTokenLength)
		{
			hash = null;
			return false;
		}

		Span<byte> utf8 = stackalloc byte[MaxTokenLength];
		var byteCount = Encoding.UTF8.GetBytes(token, utf8);

		Span<byte> digest = stackalloc byte[SHA256.HashSizeInBytes];
		SHA256.HashData(utf8[..byteCount], digest);

		hash = Convert.ToHexStringLower(digest);
		return true;
	}

	/// <summary>
	/// Hashes a token StoCash just generated itself, where the input is known
	/// to be well-formed.
	/// </summary>
	public static string Hash(ReadOnlySpan<char> token) =>
		TryHash(token, out var hash)
			? hash
			: throw new ArgumentException("Token is not a valid credential.", nameof(token));

	/// <summary>
	/// The clear-text fragment stored alongside the hash so a user can tell
	/// their keys apart without StoCash ever being able to show the secret.
	/// </summary>
	public static string Preview(string token)
	{
		// A test key keeps as many random characters as a live one shows.
		var length = token.StartsWith(TestApiKeyPrefix, StringComparison.Ordinal)
			? PreviewLength + TestApiKeyPrefix.Length - ApiKeyPrefix.Length
			: PreviewLength;
		return token.Length <= length ? token : token[..length];
	}
}
