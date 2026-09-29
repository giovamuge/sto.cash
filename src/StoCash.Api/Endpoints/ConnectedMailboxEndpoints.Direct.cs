using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Connecting an inbox directly with an app password — the opt-in alternative
/// to forwarding. The password travels once, in this request body, and is
/// never returned by any route.
/// </summary>
public static partial class ConnectedMailboxEndpoints
{
	private static void MapDirect(RouteGroupBuilder group)
	{
		group.MapGet("/direct/preset", Preset);
		group.MapPost("/direct", ConnectDirectAsync);
		group.MapGet("/{id:guid}/direct", DirectStatusAsync);
		group.MapDelete("/{id:guid}/direct", DisconnectDirectAsync);
	}

	private static IResult Preset(string address)
	{
		var preset = MailProviderPresets.For(address);
		return TypedResults.Ok(
			new MailProviderPresetResponse(preset?.Host, preset?.Port, preset?.AppPasswordHelp)
		);
	}

	private static async Task<IResult> ConnectDirectAsync(
		ConnectDirectMailboxRequest request,
		ClaimsPrincipal principal,
		DirectMailboxService service,
		IngestAddressFactory addresses,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider
	)
	{
		if (
			string.IsNullOrWhiteSpace(request.Address)
			|| string.IsNullOrWhiteSpace(request.Password)
		)
		{
			return TypedResults.BadRequest(new { error = "invalid" });
		}

		DirectConnectResult result;
		try
		{
			result = await service.ConnectAsync(
				principal.RequireUserId(),
				request.Address,
				request.Password,
				request.Host,
				request.Port,
				request.Username
			);
		}
		catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
		{
			return TypedResults.BadRequest(new { error = "invalid" });
		}

		return result.Status switch
		{
			DirectConnectStatus.Connected => TypedResults.Created(
				$"/connected-mailboxes/{result.Mailbox!.Id}",
				Render(result.Mailbox, addresses, options, timeProvider)
			),
			DirectConnectStatus.AuthenticationFailed => TypedResults.BadRequest(
				new { error = "auth_failed" }
			),
			DirectConnectStatus.HostRequired => TypedResults.BadRequest(
				new { error = "host_required" }
			),
			DirectConnectStatus.NotConfigured => TypedResults.Problem(
				"Direct connections need Security__EncryptionKey.",
				statusCode: StatusCodes.Status501NotImplemented
			),
			_ => TypedResults.BadRequest(new { error = "unreachable" }),
		};
	}

	private static async Task<IResult> DirectStatusAsync(
		Guid id,
		ClaimsPrincipal principal,
		ConnectedMailboxService mailboxes,
		StoCashDbContext db
	)
	{
		if (await mailboxes.GetAsync(principal.RequireUserId(), id) is null)
		{
			return TypedResults.NotFound();
		}

		var credential = await db
			.MailboxCredentials.AsNoTracking()
			.SingleOrDefaultAsync(entry => entry.MailboxId == id);
		return credential is null
			? TypedResults.NotFound()
			: TypedResults.Ok(DirectMailboxStatusResponse.FromDomain(credential));
	}

	private static async Task<IResult> DisconnectDirectAsync(
		Guid id,
		ClaimsPrincipal principal,
		DirectMailboxService service
	) =>
		await service.DisconnectAsync(principal.RequireUserId(), id)
			? TypedResults.NoContent()
			: TypedResults.NotFound();
}
