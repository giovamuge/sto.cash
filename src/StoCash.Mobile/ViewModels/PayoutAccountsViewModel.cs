using CommunityToolkit.Mvvm.ComponentModel;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Where money arrives, and whether money arriving is noticed. Loads the
/// accounts, the bank senders and emails watching them and the owner's name —
/// the default holder of a new IBAN — together, since the screens need them
/// all. Detection is turned on and off here, per account.
/// </summary>
internal sealed partial class PayoutAccountsViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	public IReadOnlyList<PayoutAccountResponse> Accounts { get; private set; } = [];

	public IReadOnlyList<NotificationSourceResponse> Sources { get; private set; } = [];

	public IReadOnlyList<ConnectedMailboxResponse> Mailboxes { get; private set; } = [];

	public string? OwnerName { get; private set; }

	[ObservableProperty]
	public partial string? Error { get; set; }

	/// <summary>Raised after every load, so the screen redraws from one consistent state.</summary>
	public event Action? Changed;

	internal StoCashApiClient Api => api;

	/// <summary>How the account's detection stands, or null when nothing watches it.</summary>
	public BankStatus? DetectionFor(Guid accountId) =>
		Accounts.FirstOrDefault(account => account.Id == accountId) is { } account
			? BankStatuses.For(account, Sources, Mailboxes)
			: null;

	/// <summary>The bank sender watching an account, if any.</summary>
	public NotificationSourceResponse? SourceFor(PayoutAccountResponse account) =>
		Sources.FirstOrDefault(source => source.Id == account.NotificationSourceId);

	/// <summary>
	/// Turns detection on with the bank the catalog has for this account, on
	/// the chosen email. What the bank sends from comes from the catalog, never
	/// from a field the owner typed.
	/// </summary>
	internal Task EnableDetectionAsync(Guid accountId, Guid mailboxId, CatalogBank bank) =>
		RunAsync(async () =>
		{
			await api.EnableDetectionAsync(
				accountId,
				new EnableDetectionRequest(
					mailboxId,
					bank.Name,
					bank.SenderPattern,
					bank.ContentKeywords.Count > 0 ? bank.ContentKeywords : null,
					bank.AmountLabel
				)
			);
			await LoadAsync();
		});

	internal async Task RefreshAsync()
	{
		await RunAsync(LoadAsync);
	}

	private async Task LoadAsync()
	{
		var accounts = api.ListPayoutAccountsAsync();
		var sources = api.ListSourcesAsync();
		var mailboxes = api.ListMailboxesAsync();
		var me = api.MeAsync();
		await Task.WhenAll(accounts, sources, mailboxes, me);

		Accounts = await accounts;
		Sources = await sources;
		Mailboxes = await mailboxes;
		OwnerName = (await me).DisplayName;
	}

	internal Task SetDefaultAsync(Guid id) =>
		RunAsync(async () =>
		{
			await api.SetDefaultPayoutAccountAsync(id);
			Accounts = await api.ListPayoutAccountsAsync();
		});

	internal Task DeleteAsync(Guid id) =>
		RunAsync(async () =>
		{
			await api.DeletePayoutAccountAsync(id);
			Accounts = await api.ListPayoutAccountsAsync();
		});

	private async Task RunAsync(Func<Task> work)
	{
		Error = null;
		try
		{
			await work();
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
			return;
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
		catch (Exception)
		{
			Error = Strings.Web("common.genericError");
		}

		Changed?.Invoke();
	}
}
