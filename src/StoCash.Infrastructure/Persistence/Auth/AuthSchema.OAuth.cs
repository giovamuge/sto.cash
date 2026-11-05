namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>The single-use state of an OAuth round trip.</summary>
public static partial class AuthSchema
{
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
}
