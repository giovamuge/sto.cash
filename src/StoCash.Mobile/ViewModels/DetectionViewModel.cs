using StoCash.Domain.Mailboxes;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>What watches for money arriving: the connected emails and the banks linked to each.</summary>
internal sealed class DetectionViewModel(StoCashApiClient api, ISessionFlow flow)
{
	public IReadOnlyList<ConnectedMailboxResponse> Mailboxes { get; private set; } = [];

	public IReadOnlyList<NotificationSourceResponse> Sources { get; private set; } = [];

	public IReadOnlyDictionary<Guid, string> AccountNames { get; private set; } =
		new Dictionary<Guid, string>();

	public bool Failed { get; private set; }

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
			AccountNames = (await accounts).ToDictionary(
				account => account.Id,
				account => account.DisplayName
			);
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

	/// <summary>Revokes a direct connection, or removes a forwarding email with its banks.</summary>
	public async Task RemoveAsync(ConnectedMailboxResponse mailbox)
	{
		var failed = false;
		try
		{
			if (mailbox.Method == MailboxMethod.Direct)
			{
				await api.DisconnectDirectAsync(mailbox.Id);
			}
			else
			{
				await api.DeleteMailboxAsync(mailbox.Id);
			}
		}
		catch (ApiException)
		{
			failed = true;
		}

		await RefreshAsync();
		Failed |= failed;
	}
}
