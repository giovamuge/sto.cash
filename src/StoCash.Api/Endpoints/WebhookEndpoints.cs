using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Webhooks;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The key an account's callbacks are signed with.
///
/// Deliveries used to be signed with the payment's own token, on the grounds
/// that the receiver already held it. So did the payer — it is in the transfer
/// reference and on the payer page — so the signature did not distinguish
/// StoCash from the person who owed the money. This is the key that does.
/// </summary>
public static class WebhookEndpoints
{
	public static IEndpointRouteBuilder MapWebhookEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/webhooks/secret")
			.WithTags("Webhooks")
			.RequireAuthorization(ApiScopes.SessionPolicy);

		group.MapGet("/", GetAsync);
		group.MapPost("/rotate", RotateAsync);

		return app;
	}

	private static async Task<IResult> GetAsync(
		ClaimsPrincipal principal,
		WebhookSecretService secrets,
		CancellationToken cancellationToken
	)
	{
		var user = await secrets.FindAsync(principal.RequireUserId(), cancellationToken);

		return user is null
			? TypedResults.NotFound()
			: TypedResults.Ok(WebhookSecretResponse.FromDomain(user));
	}

	/// <summary>
	/// Issues a key, or replaces the one in place. The same call for both:
	/// there is nothing to revoke a signing key against, so rotating it is how
	/// a leaked one is retired, and the old key stops working immediately.
	/// </summary>
	private static async Task<IResult> RotateAsync(
		ClaimsPrincipal principal,
		WebhookSecretService secrets,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var secret = await secrets.RotateAsync(principal.RequireUserId(), cancellationToken);

		// The only response that ever carries the key.
		return secret is null
			? TypedResults.NotFound()
			: TypedResults.Ok(new IssuedWebhookSecretResponse(secret, timeProvider.GetUtcNow()));
	}
}
