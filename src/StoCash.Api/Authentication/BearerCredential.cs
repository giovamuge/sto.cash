namespace StoCash.Api.Authentication;

/// <summary>Reads the opaque credential out of an <c>Authorization: Bearer</c> header.</summary>
public static class BearerCredential
{
	private const string Prefix = "Bearer ";

	/// <returns>False when the header is absent, another scheme, or carries nothing after the prefix.</returns>
	public static bool TryRead(string? header, out string credential)
	{
		if (header is null || !header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
		{
			credential = string.Empty;
			return false;
		}

		credential = header[Prefix.Length..].Trim();
		return credential.Length > 0;
	}
}
