using System.Text.Json.Serialization;

namespace StoCash.Email.Resend;

/// <summary>Source-generated, like every other provider payload: no reflection.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ResendEmailRequest))]
[JsonSerializable(typeof(ResendError))]
internal sealed partial class ResendJsonContext : JsonSerializerContext;

internal sealed record ResendEmailRequest(
	string From,
	IReadOnlyList<string> To,
	string Subject,
	string Text
);

internal sealed class ResendError
{
	public string? Name { get; set; }

	public string? Message { get; set; }
}
