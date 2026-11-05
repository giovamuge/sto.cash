namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>Columns later added to Users.</summary>
public static partial class AuthSchema
{
	/// <summary>
	/// The callback URL moved from being asked per payment to being configured
	/// once per user. Added as a nullable column so every existing row is
	/// already valid: no callback configured is the correct state for anyone who
	/// never set one.
	/// </summary>
	private const string AddDefaultCallbackUrl = """
		ALTER TABLE Users ADD COLUMN DefaultCallbackUrl TEXT NULL;
		""";

	/// <summary>
	/// The per-account webhook signing key, replacing the payment token the
	/// callback used to be signed with. Nullable, because an account that never
	/// issues one simply gets unsigned deliveries — the same thing it got
	/// before, minus a signature that proved nothing.
	/// </summary>
	private const string AddWebhookSecret = """
		ALTER TABLE Users ADD COLUMN WebhookSecret TEXT NULL;
		ALTER TABLE Users ADD COLUMN WebhookSecretIssuedAt TEXT NULL;
		""";
}
