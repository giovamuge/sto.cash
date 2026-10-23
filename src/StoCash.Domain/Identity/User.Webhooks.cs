namespace StoCash.Domain.Identity;

/// <summary>
/// The key this account's webhook deliveries are signed with.
///
/// It exists because the previous answer — sign with the payment's own token —
/// was not a secret at all. The token goes in the transfer reference, is
/// rendered on /pay/{token}, and is handed to the payer by design, so the
/// signature did not distinguish StoCash from the person who owed the money:
/// they could send the integrator a signed "paid" callback themselves.
///
/// Per account rather than per payment for exactly that reason, and stored in
/// clear because signing needs the key back. That is why it is issued rather
/// than derived, and why rotating it is a first-class operation.
/// </summary>
public sealed partial class User
{
	public bool HasWebhookSecret => WebhookSecret is { Length: > 0 };

	/// <summary>
	/// Mints a new signing key, replacing any existing one, and returns the
	/// only copy the caller will be shown. Rotation is the same operation as
	/// issuing: a leaked key is replaced, not revoked, because there is nothing
	/// to revoke it against.
	/// </summary>
	public string RotateWebhookSecret(DateTimeOffset now)
	{
		WebhookSecret = CredentialToken.Generate(CredentialToken.WebhookSecretPrefix);
		WebhookSecretIssuedAt = now;

		return WebhookSecret;
	}

	/// <summary>
	/// The clear-text head of the key, so a user can tell the one their
	/// integration holds from one they have since rotated past. Null when no
	/// key has been issued.
	/// </summary>
	public string? WebhookSecretPreview =>
		WebhookSecret is { Length: > 0 } secret ? CredentialToken.Preview(secret) : null;
}
