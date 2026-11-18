namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>External sign-ins finished for the phone app, waiting to be collected.</summary>
public static partial class AuthSchema
{
	private const string CreateAppSignInHandoffs = """
		CREATE TABLE AppSignInHandoffs (
			Id         TEXT NOT NULL PRIMARY KEY,
			UserId     TEXT NOT NULL REFERENCES Users (Id) ON DELETE CASCADE,
			CodeHash   TEXT NOT NULL,
			Challenge  TEXT NOT NULL,
			CreatedAt  TEXT NOT NULL,
			ExpiresAt  TEXT NOT NULL,
			ConsumedAt TEXT NULL
		);

		CREATE UNIQUE INDEX UX_AppSignInHandoffs_CodeHash ON AppSignInHandoffs (CodeHash);
		CREATE INDEX IX_AppSignInHandoffs_UserId ON AppSignInHandoffs (UserId);
		""";
}
