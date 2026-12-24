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
	/// "My filter is in place." Saves how the filter picks the mail — the
	/// words it looks for, or none when it lets the marker through — so the
	/// test can pass it, then sends the test. Every call mints a fresh code, so
	/// this is also the retry.
	/// </summary>
	public Task<string?> SendProbeAsync(IReadOnlyList<string> keywords) =>
		RunAsync(async () =>
		{
			Mailbox = await api.SetProbeKeywordsAsync(Mailbox!.Id, keywords);
			Mailbox = await api.SendMailboxProbeAsync(Mailbox.Id);
			ProbeSentAt = DateTimeOffset.UtcNow;
		});

	/// <summary>Sends the test again, with the words already declared.</summary>
	public Task<string?> ResendProbeAsync() =>
		RunAsync(async () =>
		{
			Mailbox = await api.SendMailboxProbeAsync(Mailbox!.Id);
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
		catch (ApiException failure) when (failure.IsPlanLimit)
		{
			return "common.planLimit";
		}
		catch (ApiException failure)
			when (failure.Status == System.Net.HttpStatusCode.TooManyRequests)
		{
			return "connect.filter.tooMany";
		}
		catch (ApiException)
		{
			return "common.genericError";
		}
	}
}
