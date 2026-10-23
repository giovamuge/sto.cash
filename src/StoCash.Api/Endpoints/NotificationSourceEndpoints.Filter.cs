using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Email.Filters;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The two routes that make a source actually work: the filter its owner has
/// to install in their own mailbox, and the probe that proves they did.
///
/// Split from the CRUD half because these are the only handlers that reach
/// outside StoCash — one hands the user a file for their mail provider, the
/// other puts a message on the wire.
/// </summary>
public static partial class NotificationSourceEndpoints
{
	/// <summary>
	/// Serves the mailbox-side rule for this source. The generator is resolved
	/// from the source's configured format, so this endpoint never switches on
	/// <see cref="Domain.Notifications.FilterFormat"/> itself.
	///
	/// The forwarding destination is the ingest address of the source's own
	/// connected mailbox, not one global address: with a shared destination
	/// there is nothing in an arriving message that says which tenant it
	/// belongs to, and the address stops being a secret after the first user.
	/// </summary>
	private static async Task<IResult> GetFilterAsync(
		Guid id,
		ClaimsPrincipal principal,
		StoCashDbContext db,
		ConnectedMailboxService mailboxes,
		MailFilterGeneratorRegistry generators,
		IngestAddressFactory addresses
	)
	{
		var ownerUserId = principal.RequireUserId();

		var source = await db.NotificationSources.SingleOrDefaultAsync(candidate =>
			candidate.Id == id && candidate.OwnerUserId == ownerUserId
		);

		if (source is null)
		{
			return TypedResults.NotFound();
		}

		var mailbox = await mailboxes.GetAsync(ownerUserId, source.ConnectedMailboxId);
		if (mailbox is null)
		{
			return TypedResults.NotFound();
		}

		var generator = generators.For(source.FilterFormat);
		var request = new MailFilterRequest(
			source.Id,
			source.SenderPattern,
			source.ContentKeywords,
			addresses.AddressFor(mailbox),
			mailbox.Address,
			source.CreatedAt
		);

		return TypedResults.Text(generator.Generate(request), generator.ContentType);
	}

	/// <summary>
	/// The last onboarding step: the user says they have installed the filter,
	/// and StoCash sends the probe that has to come back through it. Sending it
	/// any earlier — at creation, as this used to — means sending it before a
	/// filter exists to forward it.
	/// </summary>
	private static async Task<IResult> SendProbeAsync(
		Guid id,
		ClaimsPrincipal principal,
		NotificationSourceService service
	)
	{
		var source = await service.SendProbeAsync(principal.RequireUserId(), id);

		return source is null
			? TypedResults.NotFound()
			: TypedResults.Ok(NotificationSourceResponse.FromDomain(source));
	}
}
