using System.Text.Json;

namespace StoCash.Identity.Json;

/// <summary>
/// The claims StoCash reads out of Apple's identity token. Apple's token
/// response is the same shape as Google's, so <see cref="GoogleTokenResponse"/>
/// carries it.
/// </summary>
internal sealed class AppleIdTokenPayload
{
	public string? Iss { get; set; }

	public string? Aud { get; set; }

	public long Exp { get; set; }

	public string? Sub { get; set; }

	public string? Email { get; set; }

	/// <summary>
	/// Apple has sent this as the string "true" and as a boolean; both mean
	/// verified, anything else does not.
	/// </summary>
	public JsonElement EmailVerified { get; set; }

	public bool IsEmailVerified =>
		EmailVerified.ValueKind == JsonValueKind.True
		|| (
			EmailVerified.ValueKind == JsonValueKind.String
			&& string.Equals(EmailVerified.GetString(), "true", StringComparison.OrdinalIgnoreCase)
		);
}
