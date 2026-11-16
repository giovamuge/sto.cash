namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>The single-use links that let an owner choose a new password.</summary>
public static partial class AuthSchema
{
	private const string CreatePasswordResetTokens = """
		CREATE TABLE PasswordResetTokens (
			Id         TEXT NOT NULL PRIMARY KEY,
			UserId     TEXT NOT NULL REFERENCES Users (Id) ON DELETE CASCADE,
			TokenHash  TEXT NOT NULL,
			CreatedAt  TEXT NOT NULL,
			ExpiresAt  TEXT NOT NULL,
			ConsumedAt TEXT NULL
		);

		CREATE UNIQUE INDEX UX_PasswordResetTokens_TokenHash
			ON PasswordResetTokens (TokenHash);
		CREATE INDEX IX_PasswordResetTokens_UserId ON PasswordResetTokens (UserId);
		""";
}
