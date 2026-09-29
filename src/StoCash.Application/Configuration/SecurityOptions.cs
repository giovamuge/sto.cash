namespace StoCash.Application.Configuration;

public sealed class SecurityOptions
{
	public const string SectionName = "Security";

	/// <summary>
	/// Base64 of 32 random bytes; encrypts stored mailbox app passwords. Kept
	/// in the environment, never beside the database it protects: a copied
	/// stocash.db without this key holds only ciphertext. Unset disables
	/// direct mailbox connections rather than storing anything in the clear.
	/// </summary>
	public string EncryptionKey { get; set; } = "";
}
