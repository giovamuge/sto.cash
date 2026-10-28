using CommunityToolkit.Mvvm.ComponentModel;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.ViewModels;

/// <summary>The mailbox the source belongs to, and its sto.cash inbox.</summary>
internal sealed partial class SourceDetailViewModel
{
	[ObservableProperty]
	public partial ConnectedMailboxResponse? MailboxDetails { get; set; }

	[ObservableProperty]
	public partial IReadOnlyList<InboxEntryResponse> Inbox { get; set; } = [];

	private async Task LoadMailboxAsync(Guid mailboxId)
	{
		var mailbox = await api.GetMailboxAsync(mailboxId);
		Mailbox = mailbox.Address;
		MailboxDetails = mailbox;

		// Best effort, like the console: an inbox that cannot be read hides.
		try
		{
			Inbox = await api.GetMailboxInboxAsync(mailboxId);
		}
		catch (ApiException)
		{
			Inbox = [];
		}
	}
}
