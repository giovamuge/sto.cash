namespace StoCash.Domain.Tests;

/// <summary>
/// The key an account's callbacks are signed with. It replaces the payment
/// token, which the payer holds by design and could therefore sign a forged
/// "paid" callback with.
/// </summary>
public class UserWebhookSecretTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static User NewUser() =>
		User.Register("anna@example.com", "Anna", "v1.210000.c2FsdA==.aGFzaA==", Now);

	[Fact]
	public void A_new_account_has_no_signing_key()
	{
		var user = NewUser();

		Assert.False(user.HasWebhookSecret);
		Assert.Null(user.WebhookSecret);
		Assert.Null(user.WebhookSecretPreview);
		Assert.Null(user.WebhookSecretIssuedAt);
	}

	[Fact]
	public void Rotating_issues_a_scannable_key_and_records_when()
	{
		var user = NewUser();

		var secret = user.RotateWebhookSecret(Now);

		Assert.StartsWith("whsec_", secret, StringComparison.Ordinal);
		Assert.Equal(secret, user.WebhookSecret);
		Assert.Equal(Now, user.WebhookSecretIssuedAt);
		Assert.True(user.HasWebhookSecret);
	}

	/// <summary>
	/// Rotation is the only way a leaked key is retired, so the replacement has
	/// to be a different key and the old one has to be gone.
	/// </summary>
	[Fact]
	public void Rotating_again_replaces_the_key()
	{
		var user = NewUser();

		var first = user.RotateWebhookSecret(Now);
		var second = user.RotateWebhookSecret(Now.AddDays(1));

		Assert.NotEqual(first, second);
		Assert.Equal(second, user.WebhookSecret);
		Assert.Equal(Now.AddDays(1), user.WebhookSecretIssuedAt);
	}

	/// <summary>
	/// Short enough to be useless on its own, long enough to tell the key an
	/// integration holds from one rotated past.
	/// </summary>
	[Fact]
	public void The_preview_is_a_prefix_of_the_key()
	{
		var user = NewUser();
		var secret = user.RotateWebhookSecret(Now);

		Assert.StartsWith(user.WebhookSecretPreview!, secret, StringComparison.Ordinal);
		Assert.True(user.WebhookSecretPreview!.Length < secret.Length);
	}
}
