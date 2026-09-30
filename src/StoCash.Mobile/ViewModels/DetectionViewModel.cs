using StoCash.Domain.Mailboxes;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>What watches for money arriving: mailboxes, their banks, and the health of direct logins.</summary>
internal sealed class DetectionViewModel(StoCashApiClient api, ISessionFlow flow)
{
	public IReadOnlyList<ConnectedMailboxResponse> Mailboxes { get; private set; } = [];

	public IReadOnlyList<NotificationSourceResponse> Sources { get; private set; } = [];

	public IReadOnlyDictionary<Guid, DirectMailboxStatusResponse> Direct { get; private set; } =
		new Dictionary<Guid, DirectMailboxStatusResponse>();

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

			var direct = new Dictionary<Guid, DirectMailboxStatusResponse>();
			foreach (
				var mailbox in Mailboxes.Where(mailbox => mailbox.Method == MailboxMethod.Direct)
			)
			{
				try
				{
					direct[mailbox.Id] = await api.GetDirectStatusAsync(mailbox.Id);
				}
				catch (ApiException)
				{
					// No status for this one; its row simply shows none.
				}
			}
			Direct = direct;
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

	public async Task DisconnectAsync(Guid mailboxId)
	{
		try
		{
			await api.DisconnectDirectAsync(mailboxId);
		}
		catch (ApiException)
		{
			Failed = true;
		}

		await RefreshAsync();
	}
}
