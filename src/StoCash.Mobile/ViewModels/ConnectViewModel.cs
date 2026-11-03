using StoCash.Domain.Notifications;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Connecting an email, one step at a time — the console's /email/connect. The
/// step is never stored: it is <see cref="ConnectFlow"/> applied to what the
/// server says, so leaving and coming back — here or on the web — lands on the
/// same step.
/// </summary>
internal sealed partial class ConnectViewModel(StoCashApiClient api, ISessionFlow flow)
{
	/// <summary>How long a probe usually takes, after which the likely causes are shown.</summary>
	private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2);

	public ConnectedMailboxResponse? Mailbox { get; private set; }

	/// <summary>The bank senders already on this mailbox, for the optional ready-made filter.</summary>
	public IReadOnlyList<NotificationSourceResponse> Sources { get; private set; } = [];

	public PayoutAccountResponse? Account { get; private set; }

	public bool SelfHosted { get; private set; }

	public bool ForwardingConfirmed { get; private set; }

	/// <summary>When the probe went out, or null before it did.</summary>
	public DateTimeOffset? ProbeSentAt { get; private set; }

	public bool ProbeLate => DateTimeOffset.UtcNow - ProbeSentAt > Patience;

	public Guid? AccountId { get; private set; }

	public ConnectStep Step =>
		ConnectFlow.Resolve(
			new ConnectState(SelfHosted, Mailbox, ForwardingConfirmed, ProbeSentAt is not null)
		);

	public IReadOnlyList<ConnectStep> Steps =>
		ConnectFlow.Steps(SelfHosted, Mailbox?.Provider ?? FilterFormat.Gmail);

	internal StoCashApiClient Api => api;

	/// <summary>Starts over, or resumes a mailbox where it was left.</summary>
	public void Reset(Guid? mailboxId, Guid? accountId)
	{
		Mailbox = null;
		Sources = [];
		ForwardingConfirmed = false;
		ProbeSentAt = null;
		AccountId = accountId;
		_resume = mailboxId;
	}

	private Guid? _resume;

	/// <summary>Reloads what the current step depends on. Returns a message key on failure.</summary>
	public async Task<string?> LoadAsync()
	{
		try
		{
			var status = api.GetIngestionStatusAsync();
			var accounts = api.ListPayoutAccountsAsync();
			await Task.WhenAll(status, accounts);
			SelfHosted = (await status).DeploymentMode == "SelfHosted";
			Account = (await accounts).FirstOrDefault(account => account.Id == AccountId);

			if ((_resume ?? Mailbox?.Id) is { } mailboxId)
			{
				Mailbox = await api.GetMailboxAsync(mailboxId);
				Sources =
				[
					.. (await api.ListSourcesAsync()).Where(source =>
						source.ConnectedMailboxId == mailboxId
					),
				];
				_resume = null;
			}

			await LoadInboxAsync();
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
		catch (ApiException)
		{
			return "common.genericError";
		}
	}
}
