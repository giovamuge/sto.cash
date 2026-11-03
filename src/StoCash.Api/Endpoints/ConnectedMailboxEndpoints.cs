using System.Security.Claims;
using Microsoft.Extensions.Options;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Domain.Mailboxes;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The mailboxes a customer has connected, and the ingest address derived for
/// each. One address per mailbox rather than per source: every Gmail
/// forwarding destination costs a full Google verification round trip, so a
/// user adding a third bank should not be asked for a third one.
/// </summary>
public static partial class ConnectedMailboxEndpoints
{
	public static IEndpointRouteBuilder MapConnectedMailboxEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/connected-mailboxes")
			.WithTags("Connected Mailboxes")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Mailboxes);

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		MapDirect(group);
		MapInbox(group);
		MapSetup(group);
		MapProbe(group);

		return app;
	}

	/// <summary>
	/// How a mailbox is rendered, including the two things onboarding depends
	/// on: Google's confirmation code once it arrives, and whether it has been
	/// missing long enough to say so.
	/// </summary>
	private static ConnectedMailboxResponse Render(
		ConnectedMailbox mailbox,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider
	) =>
		ConnectedMailboxResponse.FromDomain(
			mailbox,
			addresses.Domain,
			timeProvider.GetUtcNow(),
			options.Value.ForwardingConfirmationTimeout
		);

	private static async Task<IResult> CreateAsync(
		CreateConnectedMailboxRequest request,
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		IOptions<DeploymentOptions> deployment,
		TimeProvider timeProvider
	)
	{
		// SelfHosted attributes nothing by address, so it needs no key.
		if (deployment.Value.Mode == DeploymentMode.Cloud && !addresses.IsConfigured)
		{
			return TypedResults.Problem(
				"This deployment issues no ingest addresses: Ingest__Domain and "
					+ "Ingest__ServerKey are not configured.",
				statusCode: StatusCodes.Status501NotImplemented
			);
		}

		try
		{
			var mailbox = await service.CreateAsync(
				principal.RequireUserId(),
				request.Address,
				request.Provider
			);

			return TypedResults.Created(
				$"/connected-mailboxes/{mailbox.Id}",
				Render(mailbox, addresses, options, timeProvider)
			);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	private static async Task<IResult> ListAsync(
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider
	)
	{
		var mailboxes = await service.ListAsync(principal.RequireUserId());

		return TypedResults.Ok(
			mailboxes.Select(mailbox => Render(mailbox, addresses, options, timeProvider))
		);
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider
	)
	{
		var mailbox = await service.GetAsync(principal.RequireUserId(), id);

		return mailbox is null
			? TypedResults.NotFound()
			: TypedResults.Ok(Render(mailbox, addresses, options, timeProvider));
	}
}
