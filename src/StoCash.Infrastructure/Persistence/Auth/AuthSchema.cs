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
public static partial class AuthSchema
{
	public static IReadOnlyList<SqlMigration> Migrations { get; } =
	[
		new SqlMigration("20260812_0001_CreateIdentity", CreateIdentity),
		new SqlMigration("20260812_0002_CreateOAuthStates", CreateOAuthStates),
		new SqlMigration("20260812_0003_AddDefaultCallbackUrl", AddDefaultCallbackUrl),
		new SqlMigration("20260904_0004_AddWebhookSecret", AddWebhookSecret),
		new SqlMigration("20260930_0005_AddOAuthPurpose", AddOAuthPurpose),
		new SqlMigration("20261113_0006_CreatePasswordResetTokens", CreatePasswordResetTokens),
		new SqlMigration("20261118_0007_CreateAppSignInHandoffs", CreateAppSignInHandoffs),
		new SqlMigration("20261217_0008_AddApiClientTestMode", AddApiClientTestMode),
	];
}
