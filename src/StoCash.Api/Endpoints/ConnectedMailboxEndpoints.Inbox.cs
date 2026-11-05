using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Mailboxes;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The owner's sto.cash inbox: what reached a mailbox's ingest address and
/// what became of it. Scoped to the owner like every other mailbox route — a
/// mailbox id belonging to someone else reads as an empty inbox, never as
/// theirs.
/// </summary>
public static partial class ConnectedMailboxEndpoints
{
	private static void MapInbox(RouteGroupBuilder group)
	{
		group.MapGet("/inbox", GetAllInboxAsync);
		group.MapGet("/{id:guid}/inbox", GetInboxAsync);
	}

	/// <summary>
	/// Every mailbox's inbox in one list, newest first; <c>?mailbox=</c> narrows
	/// it to one. Scoped to the owner, so another owner's mailbox id reads as
	/// empty.
	/// </summary>
	private static async Task<IResult> GetAllInboxAsync(
		Guid? mailbox,
		int? limit,
		string? cursor,
		ClaimsPrincipal principal,
		MailboxInbox inbox,
		TimeProvider timeProvider,
		HttpResponse response,
		CancellationToken cancellationToken
	)
	{
		if (!Paging.TryRead(limit, null, cursor, out var page))
		{
			return Paging.InvalidCursor();
		}

		var entries = await inbox.ListAllAsync(
			principal.RequireUserId(),
			mailbox,
			page,
			cancellationToken
		);
		var now = timeProvider.GetUtcNow();

		return Paging.Respond(
			entries,
			response,
			entry => InboxEntryResponse.FromDomain(entry, now)
		);
	}

	private static async Task<IResult> GetInboxAsync(
		Guid id,
		int? limit,
		string? cursor,
		ClaimsPrincipal principal,
		MailboxInbox inbox,
		TimeProvider timeProvider,
		HttpResponse response,
		CancellationToken cancellationToken
	)
	{
		if (!Paging.TryRead(limit, null, cursor, out var page))
		{
			return Paging.InvalidCursor();
		}

		var entries = await inbox.ListAsync(principal.RequireUserId(), id, page, cancellationToken);
		var now = timeProvider.GetUtcNow();

		return Paging.Respond(
			entries,
			response,
			entry => InboxEntryResponse.FromDomain(entry, now)
		);
	}
}
