using StoCash.Domain.Webhooks;

namespace StoCash.Application.Tests;

/// <summary>
/// What a delivery is signed with.
///
/// It used to be the payment's own token, justified by the receiver already
/// holding it. So does the payer: the token is the transfer reference, it is
/// rendered on /pay/{token}, and it is given to them on purpose. Anyone who
/// owed money could therefore send the integrator a correctly signed "paid"
/// callback themselves. The key is now the account's, and the payer never
/// sees it.
/// </summary>
public class PaymentCallbackSigningTests
{
	[Fact]
	public async Task A_delivery_is_signed_with_the_accounts_webhook_key()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var secret = await fixture.Secrets.RotateAsync(owner);

		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		var request = Assert.Single(fixture.Callbacks.Requests);

		Assert.True(
			WebhookSignature.Verify(
				secret!,
				request.RequestUri!.ToString(),
				fixture.Callbacks.LastSignature!,
				DateTimeOffset.UtcNow
			)
		);
	}

	/// <summary>The regression, stated directly.</summary>
	[Fact]
	public async Task The_payment_token_no_longer_verifies_a_delivery()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		await fixture.Secrets.RotateAsync(owner);

		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		var request = Assert.Single(fixture.Callbacks.Requests);

		Assert.False(
			WebhookSignature.Verify(
				payment.Token,
				request.RequestUri!.ToString(),
				fixture.Callbacks.LastSignature!,
				DateTimeOffset.UtcNow
			)
		);
	}

	/// <summary>
	/// Rotation is how a leaked key is retired — there is nothing to revoke it
	/// against — so the previous one must stop verifying immediately.
	/// </summary>
	[Fact]
	public async Task Rotating_the_key_invalidates_the_previous_one()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();

		var first = await fixture.Secrets.RotateAsync(owner);
		var second = await fixture.Secrets.RotateAsync(owner);

		Assert.NotEqual(first, second);

		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		var url = Assert.Single(fixture.Callbacks.Requests).RequestUri!.ToString();
		var header = fixture.Callbacks.LastSignature!;

		Assert.True(WebhookSignature.Verify(second!, url, header, DateTimeOffset.UtcNow));
		Assert.False(WebhookSignature.Verify(first!, url, header, DateTimeOffset.UtcNow));
	}

	/// <summary>
	/// An account that never issued a key still gets its callbacks — unsigned.
	/// Refusing to deliver would silently break every integration that
	/// upgraded into this change.
	/// </summary>
	[Fact]
	public async Task An_account_with_no_key_still_receives_an_unsigned_delivery()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();

		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		Assert.Single(fixture.Callbacks.Requests);
		Assert.Null(fixture.Callbacks.LastSignature);
	}
}
