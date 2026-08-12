using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Identity;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Managing the keys a user issues for their own scripts and integrations.
///
/// The whole group requires authorization, and every handler passes the
/// caller's own id down to the service — a key id alone never selects a key,
/// so guessing one reveals nothing.
/// </summary>
public static class ApiKeyEndpoints
{
	public static IEndpointRouteBuilder MapApiKeyEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api-keys").WithTags("API keys").RequireAuthorization();

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapPost("/{id:guid}/revoke", RevokeAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreateApiKeyRequest request,
		ClaimsPrincipal principal,
		ApiKeyService apiKeys
	)
	{
		try
		{
			var issued = await apiKeys.IssueAsync(
				principal.RequireUserId(),
				request.Name,
				request.Scopes,
				request.ExpiresAt
			);

			// The only response that ever carries the secret.
			return TypedResults.Created(
				$"/api-keys/{issued.Client.Id}",
				new IssuedApiKeyResponse(ApiKeyResponse.FromDomain(issued.Client), issued.Secret)
			);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	private static async Task<IResult> ListAsync(ClaimsPrincipal principal, ApiKeyService apiKeys)
	{
		var keys = await apiKeys.ListAsync(principal.RequireUserId());
		return TypedResults.Ok(keys.Select(ApiKeyResponse.FromDomain));
	}

	private static async Task<IResult> RevokeAsync(
		Guid id,
		ClaimsPrincipal principal,
		ApiKeyService apiKeys
	)
	{
		var revoked = await apiKeys.RevokeAsync(principal.RequireUserId(), id);
		return revoked ? TypedResults.NoContent() : TypedResults.NotFound();
	}
}
