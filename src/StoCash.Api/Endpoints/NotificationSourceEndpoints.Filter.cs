using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Email.Filters;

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
		NotificationSourceQueries queries,
		ConnectedMailboxService mailboxes,
		MailFilterGeneratorRegistry generators,
		IngestAddressFactory addresses,
		CancellationToken cancellationToken
	)
	{
		var ownerUserId = principal.RequireUserId();

		var source = await queries.GetAsync(ownerUserId, id, cancellationToken);

		if (source is null)
		{
			return TypedResults.NotFound();
		}

		var mailbox = await mailboxes.GetAsync(
			ownerUserId,
			source.ConnectedMailboxId,
			cancellationToken
		);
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
}
