namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>Test-mode API keys: every key issued before them is a live one.</summary>
public static partial class AuthSchema
{
	private const string AddApiClientTestMode = """
		ALTER TABLE ApiClients ADD COLUMN IsTest INTEGER NOT NULL DEFAULT 0;
		""";
}
