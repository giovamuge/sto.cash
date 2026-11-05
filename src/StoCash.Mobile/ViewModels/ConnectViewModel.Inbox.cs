using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.ViewModels;

/// <summary>The mailbox's sto.cash inbox, shown while forwarding is being set up.</summary>
internal sealed partial class ConnectViewModel
{
	public IReadOnlyList<InboxEntryResponse> Inbox { get; private set; } = [];

	/// <summary>
	/// Best effort: the inbox explains the setup, it does not drive it, so a
	/// failure to read it leaves the step working with an empty list.
	/// </summary>
	private async Task LoadInboxAsync()
	{
		try
		{
			Inbox = Mailbox is { } mailbox ? await api.GetMailboxInboxAsync(mailbox.Id) : [];
		}
		catch (ApiException)
		{
			Inbox = [];
		}
	}
}
