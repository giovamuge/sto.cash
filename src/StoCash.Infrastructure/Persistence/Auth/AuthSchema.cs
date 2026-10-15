namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// The schema behind identity, as ordered forward steps.
///
/// Table and column names follow the PascalCase convention EF Core already
/// produced for the rest of the database. Idiomatic SQL would prefer
/// snake_case, but one database with two naming conventions is a tax on
/// everyone who ever writes a query against it, and consistency is worth more
/// here than idiom.
/// </summary>
public static class AuthSchema
{
	public static IReadOnlyList<SqlMigration> Migrations { get; } =
	[
		new SqlMigration("20260812_0001_CreateIdentity", CreateIdentity),
		new SqlMigration("20260812_0002_CreateOAuthStates", CreateOAuthStates),
		new SqlMigration("20260812_0003_AddDefaultCallbackUrl", AddDefaultCallbackUrl),
		new SqlMigration("20260904_0004_AddWebhookSecret", AddWebhookSecret),
		new SqlMigration("20260930_0005_AddOAuthPurpose", AddOAuthPurpose),
	];

	/// <summary>
	/// The same single-use state now also carries a mailbox grant (Gmail
	/// read-only access), which has to remember who asked for it: the
	/// callback arrives without a credential. Every existing row was a
	/// sign-in, which is what the default says.
	/// </summary>
	private const string AddOAuthPurpose = """
		ALTER TABLE OAuthAuthorizationStates ADD COLUMN Purpose INTEGER NOT NULL DEFAULT 0;
		ALTER TABLE OAuthAuthorizationStates ADD COLUMN UserId TEXT NULL;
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
	/// In-flight external sign-ins. Deliberately holds no foreign key to
	/// Users: an attempt starts before StoCash knows — or has any reason to
	/// trust — who is behind it.
	/// </summary>
	private const string CreateOAuthStates = """
		CREATE TABLE OAuthAuthorizationStates (
			Id           TEXT NOT NULL PRIMARY KEY,
			Provider     INTEGER NOT NULL,
			StateHash    TEXT NOT NULL,
			CodeVerifier TEXT NOT NULL,
			ReturnUrl    TEXT NULL,
			CreatedAt    TEXT NOT NULL,
			ExpiresAt    TEXT NOT NULL,
			ConsumedAt   TEXT NULL
		);

		CREATE UNIQUE INDEX UX_OAuthAuthorizationStates_StateHash
			ON OAuthAuthorizationStates (StateHash);
		""";

	private const string CreateIdentity = """
		CREATE TABLE Users (
			Id              TEXT NOT NULL PRIMARY KEY,
			Email           TEXT NOT NULL,
			DisplayName     TEXT NULL,
			PasswordHash    TEXT NULL,
			CreatedAt       TEXT NOT NULL,
			RegisteredAt    TEXT NULL,
			EmailVerifiedAt TEXT NULL
		);

		-- One address is one account: guests and registered users share this
		-- table precisely so an invited address can become an account without
		-- ever existing twice.
		CREATE UNIQUE INDEX UX_Users_Email ON Users (Email);

		CREATE TABLE ExternalLogins (
			Id          TEXT NOT NULL PRIMARY KEY,
			UserId      TEXT NOT NULL REFERENCES Users (Id) ON DELETE CASCADE,
			Provider    INTEGER NOT NULL,
			Subject     TEXT NOT NULL,
			Email       TEXT NULL,
			CreatedAt   TEXT NOT NULL,
			LastLoginAt TEXT NOT NULL
		);

		-- The provider's own identifier is the key, never the address.
		CREATE UNIQUE INDEX UX_ExternalLogins_Provider_Subject
			ON ExternalLogins (Provider, Subject);
		CREATE INDEX IX_ExternalLogins_UserId ON ExternalLogins (UserId);

		CREATE TABLE UserSessions (
			Id                TEXT NOT NULL PRIMARY KEY,
			UserId            TEXT NOT NULL REFERENCES Users (Id) ON DELETE CASCADE,
			TokenHash         TEXT NOT NULL,
			CreatedAt         TEXT NOT NULL,
			ExpiresAt         TEXT NOT NULL,
			AbsoluteExpiresAt TEXT NOT NULL,
			LastSeenAt        TEXT NOT NULL,
			RevokedAt         TEXT NULL
		);

		-- The lookup on every authenticated request.
		CREATE UNIQUE INDEX UX_UserSessions_TokenHash ON UserSessions (TokenHash);
		CREATE INDEX IX_UserSessions_UserId ON UserSessions (UserId);

		CREATE TABLE ApiClients (
			Id          TEXT NOT NULL PRIMARY KEY,
			OwnerUserId TEXT NOT NULL REFERENCES Users (Id) ON DELETE CASCADE,
			Name        TEXT NOT NULL,
			KeyPreview  TEXT NOT NULL,
			SecretHash  TEXT NOT NULL,
			Scopes      TEXT NOT NULL,
			CreatedAt   TEXT NOT NULL,
			ExpiresAt   TEXT NULL,
			LastUsedAt  TEXT NULL,
			RevokedAt   TEXT NULL
		);

		CREATE UNIQUE INDEX UX_ApiClients_SecretHash ON ApiClients (SecretHash);
		CREATE INDEX IX_ApiClients_OwnerUserId ON ApiClients (OwnerUserId);

		CREATE TABLE EmailVerificationTokens (
			Id         TEXT NOT NULL PRIMARY KEY,
			UserId     TEXT NOT NULL REFERENCES Users (Id) ON DELETE CASCADE,
			TokenHash  TEXT NOT NULL,
			Email      TEXT NOT NULL,
			CreatedAt  TEXT NOT NULL,
			ExpiresAt  TEXT NOT NULL,
			ConsumedAt TEXT NULL
		);

		CREATE UNIQUE INDEX UX_EmailVerificationTokens_TokenHash
			ON EmailVerificationTokens (TokenHash);
		CREATE INDEX IX_EmailVerificationTokens_UserId ON EmailVerificationTokens (UserId);
		""";
}
