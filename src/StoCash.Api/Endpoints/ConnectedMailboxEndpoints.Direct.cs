using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Mailboxes;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Connecting a Gmail inbox directly, with the owner's consent on Google's own
/// screen — the opt-in alternative to forwarding. No password ever reaches
/// StoCash: the owner grants read-only access, and can withdraw it from their
/// Google account.
///
/// The callback is anonymous by necessity, like sign-in's: Google sends the
/// browser back without a StoCash credential, and the single-use state carries
/// who asked. The console receives the browser and calls it server-side.
/// </summary>
public static partial class ConnectedMailboxEndpoints
{
	private static void MapDirect(RouteGroupBuilder group)
	{
		group.MapPost("/gmail/authorize", AuthorizeGmailAsync);
		group
			.MapGet("/gmail/callback", GmailCallbackAsync)
			.AllowAnonymous()
			.RequireRateLimiting(ExternalAuthEndpoints.RateLimitPolicy);
		group.MapGet("/{id:guid}/direct", DirectStatusAsync);
		group.MapDelete("/{id:guid}/direct", DisconnectDirectAsync);
	}

	private static async Task<IResult> AuthorizeGmailAsync(
		GmailAuthorizeRequest request,
		ClaimsPrincipal principal,
		GmailConnectionService gmail,
		CancellationToken cancellationToken
	)
	{
		var url = await gmail.StartAsync(
			principal.RequireUserId(),
			request.ReturnUrl,
			request.LoginHint,
			cancellationToken
		);

		return url is null
			? ApiProblem.Create(
				StatusCodes.Status501NotImplemented,
				"gmail_not_configured",
				"Gmail connection needs OAuth__Google and Security__EncryptionKey."
			)
			: TypedResults.Ok(new GmailAuthorizeResponse(url));
	}

	private static async Task<IResult> GmailCallbackAsync(
		string? code,
		string? state,
		string? error,
		GmailConnectionService gmail,
		CancellationToken cancellationToken
	)
	{
		// The owner declined on Google's screen: routine, not a fault.
		if (error is { Length: > 0 } || code is not { Length: > 0 } || state is not { Length: > 0 })
		{
			return TypedResults.BadRequest(new GmailCallbackResponse("declined", null, null));
		}

		var outcome = await gmail.CompleteAsync(code, state, cancellationToken);
		var status = outcome.Status switch
		{
			GmailConnectStatus.Connected => "connected",
			GmailConnectStatus.ScopeNotGranted => "scope_not_granted",
			GmailConnectStatus.Rejected => "rejected",
			GmailConnectStatus.NotConfigured => "not_configured",
			GmailConnectStatus.PlanLimit => "plan_limit",
			_ => "invalid_state",
		};
		var body = new GmailCallbackResponse(status, outcome.ReturnUrl, outcome.MailboxId);

		return outcome.Status == GmailConnectStatus.Connected
			? TypedResults.Ok(body)
			: TypedResults.BadRequest(body);
	}

	private static async Task<IResult> DirectStatusAsync(
		Guid id,
		ClaimsPrincipal principal,
		MailboxQueries queries,
		CancellationToken cancellationToken
	)
	{
		var credential = await queries.GetDirectCredentialAsync(
			principal.RequireUserId(),
			id,
			cancellationToken
		);
		return credential is null
			? TypedResults.NotFound()
			: TypedResults.Ok(DirectMailboxStatusResponse.FromDomain(credential));
	}

	private static async Task<IResult> DisconnectDirectAsync(
		Guid id,
		ClaimsPrincipal principal,
		GmailConnectionService gmail,
		CancellationToken cancellationToken
	) =>
		await gmail.DisconnectAsync(principal.RequireUserId(), id, cancellationToken)
			? TypedResults.NoContent()
			: TypedResults.NotFound();
}
