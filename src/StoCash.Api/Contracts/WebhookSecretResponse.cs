using StoCash.Domain.Identity;

namespace StoCash.Api.Contracts;

/// <summary>
/// What can be said about an account's signing key without disclosing it: that
/// one exists, which one it is, and when it was issued.
/// </summary>
public sealed record WebhookSecretResponse(
	bool Configured,
	string? SecretPreview,
	DateTimeOffset? IssuedAt
)
{
	public static WebhookSecretResponse FromDomain(User user) =>
		new(user.HasWebhookSecret, user.WebhookSecretPreview, user.WebhookSecretIssuedAt);
}

/// <param name="Secret">
/// Clear-text signing key. Returned by the rotate call and never again — a
/// replacement is one more call away, so there is no reason to expose a
/// permanent read of it.
/// </param>
public sealed record IssuedWebhookSecretResponse(string Secret, DateTimeOffset IssuedAt);
