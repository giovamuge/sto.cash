using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.ViewModels;

/// <summary>Everything forwarded to the emails, a page at a time, grouped per email.</summary>
internal sealed partial class MailViewModel
{
	/// <summary>Where the next page of the inbox starts; null when there is none.</summary>
	public string? Next { get; private set; }

	private List<InboxEntryResponse> _entries = [];

	/// <summary>The next page of the inbox, added under the ones shown.</summary>
	public async Task LoadMoreAsync()
	{
		if (Next is not { } cursor)
		{
			return;
		}

		try
		{
			await ReadInboxPageAsync(cursor);
			Group();
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (Exception)
		{
			Failed = true;
		}
	}

	/// <summary>
	/// One read for every mailbox, newest first, ordered by the API. Best
	/// effort: an inbox that cannot be read is left as it is rather than
	/// failing the rest.
	/// </summary>
	private async Task ReadInboxPageAsync(string? cursor)
	{
		try
		{
			var page = await api.ListInboxAsync(cursor);
			_entries.AddRange(page.Entries);
			Next = page.Next;
		}
		catch (ApiException failure) when (!failure.IsUnauthorized)
		{
			Next = null;
		}
	}

	/// <summary>
	/// The screen shows one group per email; each keeps the API's order. One
	/// pass over the entries, whatever the number of emails.
	/// </summary>
	private void Group()
	{
		var byMailbox = new Dictionary<Guid, List<InboxEntryResponse>>(Mailboxes.Count);
		foreach (var mailbox in Mailboxes)
		{
			byMailbox[mailbox.Id] = [];
		}

		foreach (var entry in _entries)
		{
			if (byMailbox.TryGetValue(entry.ConnectedMailboxId, out var entries))
			{
				entries.Add(entry);
			}
		}

		var inboxes = new (ConnectedMailboxResponse, IReadOnlyList<InboxEntryResponse>)[
			Mailboxes.Count
		];
		for (var index = 0; index < inboxes.Length; index++)
		{
			inboxes[index] = (Mailboxes[index], byMailbox[Mailboxes[index].Id]);
		}

		Inboxes = inboxes;
	}
}
