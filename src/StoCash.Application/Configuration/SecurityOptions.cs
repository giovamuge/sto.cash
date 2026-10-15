namespace StoCash.Application.Configuration;

public sealed class SecurityOptions
{
	public const string SectionName = "Security";

	/// <summary>
	/// Base64 of 32 random bytes; encrypts stored Gmail grants (refresh tokens). Kept
	/// in the environment, never beside the database it protects: a copied
	/// stocash.db without this key holds only ciphertext. Unset disables
	/// the Gmail direct connection rather than storing anything in the clear.
	/// </summary>
	public string EncryptionKey { get; set; } = "";
}
