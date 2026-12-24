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
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		// SelfHosted attributes nothing by address, so it needs no key.
		if (deployment.Value.Mode == DeploymentMode.Cloud && !addresses.IsConfigured)
		{
			return ApiProblem.Create(
				StatusCodes.Status501NotImplemented,
				"ingest_not_configured",
				"This deployment issues no ingest addresses: Ingest__Domain and "
					+ "Ingest__ServerKey are not configured."
			);
		}

		if (
			!string.IsNullOrWhiteSpace(request.Address)
			&& !await service.CanConnectAsync(
				principal.RequireUserId(),
				request.Address,
				cancellationToken
			)
		)
		{
			return PlanProblem.Mailboxes();
		}

		var created = await service.TryCreateAsync(
			principal.RequireUserId(),
			request.Address,
			request.Provider,
			cancellationToken
		);

		return created.IsValid
			? TypedResults.Created(
				$"/connected-mailboxes/{created.Value!.Id}",
				Render(created.Value, addresses, options, timeProvider)
			)
			: ApiProblem.Invalid(created.Problem);
	}

	private static async Task<IResult> ListAsync(
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var mailboxes = await service.ListAsync(principal.RequireUserId(), cancellationToken);

		return TypedResults.Ok(
			mailboxes.Select(mailbox => Render(mailbox, addresses, options, timeProvider)).ToArray()
		);
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		ConnectedMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var mailbox = await service.GetAsync(principal.RequireUserId(), id, cancellationToken);

		return mailbox is null
			? TypedResults.NotFound()
			: TypedResults.Ok(Render(mailbox, addresses, options, timeProvider));
	}
}
