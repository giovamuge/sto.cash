using System.Security.Claims;
using Microsoft.Extensions.Options;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Application.Validation;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The forwarding test: the words the owner's filter looks for, and sending
/// the probe that must come back through it.
/// </summary>
public static partial class ConnectedMailboxEndpoints
{
	/// <summary>
	/// The probe goes to an address the owner typed and nobody verified, so
	/// how often it can be sent is capped like the anonymous routes.
	/// </summary>
	public const string ProbeRateLimitPolicy = "connected-mailbox-probe";

	private static void MapProbe(RouteGroupBuilder group)
	{
		group.MapPut("/{id:guid}/probe-keywords", SetProbeKeywordsAsync);
		group
			.MapPost("/{id:guid}/send-probe", SendProbeAsync)
			.RequireRateLimiting(ProbeRateLimitPolicy);
	}

	private static async Task<IResult> SetProbeKeywordsAsync(
		Guid id,
		ProbeKeywordsRequest request,
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var saved = await Validated.RunAsync(() =>
			service.SetProbeKeywordsAsync(
				principal.RequireUserId(),
				id,
				request.Keywords,
				cancellationToken
			)
		);

		if (!saved.IsValid)
		{
			return ApiProblem.Invalid(saved.Problem);
		}

		return saved.Value is null
			? TypedResults.NotFound()
			: TypedResults.Ok(Render(saved.Value, addresses, options, timeProvider));
	}

	/// <summary>
	/// "My filter is in place." Mints a fresh code and mails the probe; it
	/// comes back only if the owner's filter forwards it.
	/// </summary>
	private static async Task<IResult> SendProbeAsync(
		Guid id,
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var mailbox = await service.SendProbeAsync(
			principal.RequireUserId(),
			id,
			cancellationToken
		);

		return mailbox is null
			? TypedResults.NotFound()
			: TypedResults.Ok(Render(mailbox, addresses, options, timeProvider));
	}
}
