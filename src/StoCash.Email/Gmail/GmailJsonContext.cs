using System.Text.Json.Serialization;

namespace StoCash.Email.Gmail;

/// <summary>Source-generated, like every other provider response: no reflection.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GmailMessageList))]
[JsonSerializable(typeof(GmailRawMessage))]
internal sealed partial class GmailJsonContext : JsonSerializerContext;

internal sealed class GmailMessageList
{
	public List<GmailMessageRef>? Messages { get; set; }

	public string? NextPageToken { get; set; }
}

internal sealed class GmailMessageRef
{
	public string? Id { get; set; }
}

/// <summary><c>format=raw</c>: the whole RFC 822 message, base64url, and when Google received it.</summary>
internal sealed class GmailRawMessage
{
	public string? Raw { get; set; }

	/// <summary>Unix milliseconds, sent by Gmail as a string.</summary>
	public string? InternalDate { get; set; }
}
