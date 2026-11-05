using StoCash.Domain.Mailboxes;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// The connected emails, per email the accounts whose bank writes to it, and
/// everything forwarded to each — read on its own, best effort: an inbox that
/// cannot be read is left empty rather than failing the rest.
/// Bank senders no account points at — left from before senders belonged to
/// accounts — are listed only to be removed.
/// </summary>
internal sealed class MailViewModel(StoCashApiClient api, ISessionFlow flow)
{
	public IReadOnlyList<ConnectedMailboxResponse> Mailboxes { get; private set; } = [];

	public IReadOnlyList<NotificationSourceResponse> Sources { get; private set; } = [];

	public IReadOnlyList<PayoutAccountResponse> Accounts { get; private set; } = [];

	public IReadOnlyList<(
		ConnectedMailboxResponse Mailbox,
		IReadOnlyList<InboxEntryResponse> Entries
	)> Inboxes { get; private set; } = [];

	public bool Failed { get; private set; }

	/// <summary>Set after a test was sent from here, to say so.</summary>
	public bool ProbeSent { get; private set; }

	public async Task RefreshAsync()
	{
		Failed = false;
		try
		{
			var mailboxes = api.ListMailboxesAsync();
			var sources = api.ListSourcesAsync();
			var accounts = api.ListPayoutAccountsAsync();
			await Task.WhenAll(mailboxes, sources, accounts);

			Mailboxes = await mailboxes;
			Sources = await sources;
			Accounts = await accounts;
			_entries = [];
			Next = null;
			await ReadInboxPageAsync(null);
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

	/// <summary>The screen shows one group per email; each keeps the API's order.</summary>
	private void Group() =>
		Inboxes = [
			.. Mailboxes.Select(mailbox =>
				(
					mailbox,
					(IReadOnlyList<InboxEntryResponse>)
						[.. _entries.Where(entry => entry.ConnectedMailboxId == mailbox.Id)]
				)
			),
		];

	/// <summary>Each account linked to the email, with the bank sender behind it.</summary>
	public IEnumerable<(PayoutAccountResponse Account, NotificationSourceResponse Source)> Linked(
		ConnectedMailboxResponse mailbox
	) =>
		Accounts
			.Select(account =>
				(
					account,
					Sources.FirstOrDefault(source => source.Id == account.NotificationSourceId)
				)
			)
			.Where(pair => pair.Item2?.ConnectedMailboxId == mailbox.Id)
			.Select(pair => (pair.account, pair.Item2!));

	/// <summary>Bank senders on the email that no account points at.</summary>
	public IEnumerable<NotificationSourceResponse> Unlinked(ConnectedMailboxResponse mailbox) =>
		Sources.Where(source =>
			source.ConnectedMailboxId == mailbox.Id
			&& !Accounts.Any(account => account.NotificationSourceId == source.Id)
		);

	/// <summary>Sends the verification email again, to check the forwarding still works.</summary>
	public Task ResendProbeAsync(ConnectedMailboxResponse mailbox) =>
		RunAsync(async () =>
		{
			await api.SendMailboxProbeAsync(mailbox.Id);
			ProbeSent = true;
		});

	public Task RemoveSenderAsync(NotificationSourceResponse source) =>
		RunAsync(() => api.DeleteSourceAsync(source.Id));

	/// <summary>Revokes a direct connection, or removes a forwarding email with its detection.</summary>
	public Task RemoveAsync(ConnectedMailboxResponse mailbox) =>
		RunAsync(() =>
			mailbox.Method == MailboxMethod.Direct
				? api.DisconnectDirectAsync(mailbox.Id)
				: api.DeleteMailboxAsync(mailbox.Id)
		);

	private async Task RunAsync(Func<Task> work)
	{
		ProbeSent = false;
		var failed = false;
		try
		{
			await work();
		}
		catch (ApiException)
		{
			failed = true;
		}

		var sent = ProbeSent;
		await RefreshAsync();
		Failed |= failed;
		ProbeSent = sent;
	}
}
