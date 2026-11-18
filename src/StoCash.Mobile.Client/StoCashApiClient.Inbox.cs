using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>What reached the ingest addresses: one mailbox's, or all of them paged.</summary>
public sealed partial class StoCashApiClient
{
	/// <summary>What reached the mailbox's ingest address, newest first.</summary>
	public Task<IReadOnlyList<InboxEntryResponse>> GetMailboxInboxAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/connected-mailboxes/{id}/inbox",
			StoCashJsonContext.Default.IReadOnlyListInboxEntryResponse,
			cancellationToken
		);

	/// <summary>
	/// One page of every mailbox's inbox together, newest first. The next page
	/// starts at <see cref="InboxPage.Next"/>, which is handed back untouched.
	/// </summary>
	public async Task<InboxPage> ListInboxAsync(
		string? cursor = null,
		int limit = 50,
		CancellationToken cancellationToken = default
	)
	{
		var path = $"/connected-mailboxes/inbox?limit={limit}";
		if (cursor is not null)
		{
			path += $"&cursor={Uri.EscapeDataString(cursor)}";
		}

		var page = await GetPageAsync(
				path,
				StoCashJsonContext.Default.IReadOnlyListInboxEntryResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
		return new InboxPage(page.Items, page.Next);
	}
}
