using CommunityToolkit.Mvvm.ComponentModel;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>What detection says about one account: which sources confirm money into it.</summary>
internal sealed record Detection(IReadOnlyList<string> Connected, int Pending);

/// <summary>
/// Where money arrives, and whether money arriving is noticed. Loads the
/// accounts, the sources watching them and the owner's name — the default
/// holder of a new IBAN — together, since the screen needs all three.
/// </summary>
internal sealed partial class PayoutAccountsViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	public IReadOnlyList<PayoutAccountResponse> Accounts { get; private set; } = [];

	public IReadOnlyList<NotificationSourceResponse> Sources { get; private set; } = [];

	public string? OwnerName { get; private set; }

	[ObservableProperty]
	public partial string? Error { get; set; }

	/// <summary>Raised after every load, so the screen redraws from one consistent state.</summary>
	public event Action? Changed;

	internal StoCashApiClient Api => api;

	public Detection DetectionFor(Guid accountId)
	{
		var linked = Sources.Where(source => source.PayoutAccountId == accountId).ToList();
		return new Detection(
			[
				.. linked
					.Where(source => source.State == EmailConnectionState.Connected)
					.Select(source => source.DisplayName),
			],
			linked.Count(source => source.State == EmailConnectionState.Pending)
		);
	}

	/// <summary>The connected source reporting on an account, if there is one.</summary>
	public NotificationSourceResponse? ConnectedSourceFor(Guid accountId) =>
		Sources.FirstOrDefault(source =>
			source.PayoutAccountId == accountId && source.State == EmailConnectionState.Connected
		);

	internal async Task RefreshAsync()
	{
		await RunAsync(async () =>
		{
			var accounts = api.ListPayoutAccountsAsync();
			var sources = api.ListSourcesAsync();
			var me = api.MeAsync();
			await Task.WhenAll(accounts, sources, me);

			Accounts = await accounts;
			Sources = await sources;
			OwnerName = (await me).DisplayName;
		});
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
