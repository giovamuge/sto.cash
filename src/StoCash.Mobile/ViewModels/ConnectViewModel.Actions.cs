using StoCash.Domain.Notifications;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.ViewModels;

/// <summary>What each step does when the owner moves it on.</summary>
internal sealed partial class ConnectViewModel
{
	public Task<string?> ConnectAsync(string address, ForwardingKind kind) =>
		RunAsync(async () =>
		{
			Mailbox = await api.ConnectMailboxAsync(
				new CreateConnectedMailboxRequest(
					address.Trim(),
					SelfHosted ? FilterFormat.Manual : ForwardingKinds.FormatOf(kind)
				)
			);
			ForwardingConfirmed = false;
		});

	/// <summary>
	/// Links the chosen catalog banks to the mailbox. What each bank sends from
	/// comes from the catalog, never from a field the owner typed.
	/// </summary>
	public Task<string?> AddBanksAsync(IReadOnlyList<CatalogBank> banks) =>
		RunAsync(async () =>
		{
			foreach (var bank in banks)
			{
				await api.CreateSourceAsync(
					new CreateNotificationSourceRequest(
						Mailbox!.Id,
						bank.Name,
						bank.SenderPattern,
						bank.ContentKeywords.Count > 0 ? bank.ContentKeywords : null,
						SelfHosted ? FilterFormat.Manual : Mailbox.Provider,
						bank.AmountLabel,
						PayoutAccountId: AccountId
					)
				);
			}
			Adding = false;
		});

	/// <summary>
	/// "I have imported the filter." Any bank of the mailbox carries the probe —
	/// the rule is one, and the probe coming back connects them all.
	/// </summary>
	public Task<string?> SendProbeAsync() =>
		RunAsync(async () =>
		{
			var carrier =
				Sources.FirstOrDefault(source => source.State == EmailConnectionState.Pending)
				?? Sources[0];
			await api.SendProbeAsync(carrier.Id);
			ProbeSentAt = DateTimeOffset.UtcNow;
		});

	/// <summary>"I confirmed." Nothing on our side can check; the flow simply moves on.</summary>
	public void ConfirmForwarding() => ForwardingConfirmed = true;

	/// <summary>Back to the filter from the check, to fix it and send the probe again.</summary>
	public void BackToFilter() => ProbeSentAt = null;

	private async Task<string?> RunAsync(Func<Task> work)
	{
		try
		{
			await work();
			return null;
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
			return null;
		}
		catch (ApiUnavailableException)
		{
			return "common.unavailableBody";
		}
		catch (ApiException failure)
			when (failure.Status == System.Net.HttpStatusCode.NotImplemented)
		{
			return "connect.email.unavailable";
		}
		catch (ApiException)
		{
			return "common.genericError";
		}
	}
}
