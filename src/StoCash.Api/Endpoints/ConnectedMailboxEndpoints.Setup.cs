using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Email.Filters;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The mailbox as a whole: the one filter that carries every bank on it, and
/// taking it off the account.
///
/// One filter for all of them because the banks are chosen together when the
/// mailbox is connected: the owner imports one rule, and the probe that comes
/// back through it proves the forwarding and the marker all of them share.
/// </summary>
public static partial class ConnectedMailboxEndpoints
{
	private static void MapSetup(RouteGroupBuilder group)
	{
		group.MapGet("/{id:guid}/filter", GetFilterAsync);
		group.MapDelete("/{id:guid}", DeleteAsync);
	}

	/// <summary>
	/// Every bank on the mailbox in one rule, in the mailbox's own format. A
	/// mailbox with no bank yet has nothing to filter for: 409, not an empty
	/// rule that would forward only the probe.
	/// </summary>
	private static async Task<IResult> GetFilterAsync(
		Guid id,
		ClaimsPrincipal principal,
		NotificationSourceQueries sourceQueries,
		ConnectedMailboxService mailboxes,
		MailFilterGeneratorRegistry generators,
		IngestAddressFactory addresses,
		CancellationToken cancellationToken
	)
	{
		var ownerUserId = principal.RequireUserId();
		var mailbox = await mailboxes.GetAsync(ownerUserId, id, cancellationToken);
		if (mailbox is null)
		{
			return TypedResults.NotFound();
		}

		// Oldest first, so the rule reads in the order the banks were added.
		var sources = await sourceQueries.ListForMailboxAsync(ownerUserId, id, cancellationToken);
		if (sources.Count == 0)
		{
			return ApiProblem.Conflict(
				"no_sources",
				"This mailbox has no bank yet, so there is nothing to filter for."
			);
		}

		var generator = generators.For(mailbox.Provider);
		var request = new MailFilterRequest(
			mailbox.Id,
			[
				.. sources.Select(source => new MailFilterSender(
					source.SenderPattern,
					source.ContentKeywords
				)),
			],
			addresses.AddressFor(mailbox),
			mailbox.Address,
			sources[^1].CreatedAt
		);

		return TypedResults.Text(generator.Generate(request), generator.ContentType);
	}

	/// <summary>
	/// Removes a forwarding mailbox, its banks and its inbox. A direct one is
	/// disconnected through <c>DELETE /{id}/direct</c> instead, which revokes
	/// the grant at Google — 409 here rather than leaving the grant alive.
	/// </summary>
	private static async Task<IResult> DeleteAsync(
		Guid id,
		ClaimsPrincipal principal,
		MailboxRemovalService removals,
		CancellationToken cancellationToken
	) =>
		await removals.RemoveMailboxAsync(principal.RequireUserId(), id, cancellationToken) switch
		{
			MailboxRemoval.Removed => TypedResults.NoContent(),
			MailboxRemoval.DirectConnection => ApiProblem.Conflict(
				"direct_connection",
				"A direct connection is disconnected through its own route, which revokes the grant."
			),
			_ => TypedResults.NotFound(),
		};
}
