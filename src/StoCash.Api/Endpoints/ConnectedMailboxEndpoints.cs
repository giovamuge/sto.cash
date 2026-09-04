using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Mailboxes;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The mailboxes a customer has connected, and the ingest address derived for
/// each. One address per mailbox rather than per source: every Gmail
/// forwarding destination costs a full Google verification round trip, so a
/// user adding a third bank should not be asked for a third one.
/// </summary>
public static class ConnectedMailboxEndpoints
{
	public static IEndpointRouteBuilder MapConnectedMailboxEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/connected-mailboxes")
			.WithTags("Connected Mailboxes")
			.RequireAuthorization();

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreateConnectedMailboxRequest request,
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses
	)
	{
		if (!addresses.IsConfigured)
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
				ConnectedMailboxResponse.FromDomain(mailbox, addresses.Domain)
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
		IngestAddressFactory addresses
	)
	{
		var mailboxes = await service.ListAsync(principal.RequireUserId());

		return TypedResults.Ok(
			mailboxes.Select(mailbox =>
				ConnectedMailboxResponse.FromDomain(mailbox, addresses.Domain)
			)
		);
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses
	)
	{
		var mailbox = await service.GetAsync(principal.RequireUserId(), id);

		return mailbox is null
			? TypedResults.NotFound()
			: TypedResults.Ok(ConnectedMailboxResponse.FromDomain(mailbox, addresses.Domain));
	}
}
