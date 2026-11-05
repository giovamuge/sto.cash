using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Identity;
using StoCash.Application.Validation;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Managing the keys a user issues for their own scripts and integrations.
///
/// The whole group requires a user's session, never an API key: a leaked key
/// must not be able to issue a wider one or see the others. Every handler
/// passes the caller's own id down to the service — a key id alone never
/// selects a key, so guessing one reveals nothing.
/// </summary>
public static class ApiKeyEndpoints
{
	public static IEndpointRouteBuilder MapApiKeyEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api-keys")
			.WithTags("API keys")
			.RequireAuthorization(ApiScopes.SessionPolicy);

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapPost("/{id:guid}/revoke", RevokeAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreateApiKeyRequest request,
		ClaimsPrincipal principal,
		ApiKeyService apiKeys,
		CancellationToken cancellationToken
	)
	{
		if (ApiScopes.Unknown(request.Scopes) is [_, ..] unknown)
		{
			return ApiProblem.BadRequest(
				"unknown_scope",
				$"Unknown scope: {string.Join(", ", unknown)}. "
					+ $"Known scopes: {string.Join(", ", ApiScopes.All)}."
			);
		}

		var issued = await Validated.RunAsync(() =>
			apiKeys.IssueAsync(
				principal.RequireUserId(),
				request.Name,
				request.Scopes,
				request.ExpiresAt,
				cancellationToken
			)
		);

		// The only response that ever carries the secret.
		return issued.IsValid
			? TypedResults.Created(
				$"/api-keys/{issued.Value!.Client.Id}",
				new IssuedApiKeyResponse(
					ApiKeyResponse.FromDomain(issued.Value.Client),
					issued.Value.Secret
				)
			)
			: ApiProblem.Invalid(issued.Problem);
	}

	private static async Task<IResult> ListAsync(
		ClaimsPrincipal principal,
		ApiKeyService apiKeys,
		CancellationToken cancellationToken
	)
	{
		var keys = await apiKeys.ListAsync(principal.RequireUserId(), cancellationToken);
		return TypedResults.Ok(keys.Select(ApiKeyResponse.FromDomain).ToArray());
	}

	private static async Task<IResult> RevokeAsync(
		Guid id,
		ClaimsPrincipal principal,
		ApiKeyService apiKeys,
		CancellationToken cancellationToken
	)
	{
		var revoked = await apiKeys.RevokeAsync(principal.RequireUserId(), id, cancellationToken);
		return revoked ? TypedResults.NoContent() : TypedResults.NotFound();
	}
}
