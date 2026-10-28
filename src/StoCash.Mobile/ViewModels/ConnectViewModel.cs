using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Connecting a bank's notifications, one step at a time — the console's
/// /banks/connect. The step is never stored: it is <see cref="ConnectFlow"/>
/// applied to what the server says, so leaving and coming back — here or on
/// the web — lands on the same step.
/// </summary>
internal sealed partial class ConnectViewModel(
	StoCashApiClient api,
	ISessionFlow flow,
	GmailConsent consent
)
{
	public ConnectedMailboxResponse? Mailbox { get; private set; }

	public NotificationSourceResponse? Source { get; private set; }

	public IReadOnlyList<ConnectedMailboxResponse> Mailboxes { get; private set; } = [];

	public PayoutAccountResponse? Account { get; private set; }

	public bool SelfHosted { get; private set; }

	public bool ForwardingConfirmed { get; set; }

	public bool ProbeSent { get; private set; }

	public string? Filter { get; private set; }

	public Guid? AccountId { get; set; }

	public ConnectStep Step =>
		ConnectFlow.Resolve(
			new ConnectState(SelfHosted, Mailbox, Source, ForwardingConfirmed, ProbeSent)
		);

	public IReadOnlyList<ConnectStep> Steps =>
		ConnectFlow.Steps(
			SelfHosted,
			Mailbox?.Provider ?? FilterFormat.Gmail,
			Mailbox?.Method == MailboxMethod.Direct
		);

	internal StoCashApiClient Api => api;

	/// <summary>Starts over, or resumes a source or mailbox where it was left.</summary>
	public void Reset(Guid? sourceId, Guid? mailboxId, Guid? accountId)
	{
		Mailbox = null;
		Source = null;
		Filter = null;
		ForwardingConfirmed = mailboxId is not null;
		ProbeSent = false;
		AccountId = accountId;
		_resumeSource = sourceId;
		_resumeMailbox = mailboxId;
	}

	private Guid? _resumeSource;
	private Guid? _resumeMailbox;

	/// <summary>Reloads what the current step depends on. Returns a message key on failure.</summary>
	public async Task<string?> LoadAsync()
	{
		try
		{
			var status = api.GetIngestionStatusAsync();
			var mailboxes = api.ListMailboxesAsync();
			var accounts = api.ListPayoutAccountsAsync();
			await Task.WhenAll(status, mailboxes, accounts);

			SelfHosted = (await status).DeploymentMode == "SelfHosted";
			Mailboxes = await mailboxes;

			if ((_resumeSource ?? Source?.Id) is { } sourceId)
			{
				Source = await api.GetSourceAsync(sourceId);
				_resumeMailbox = Source.ConnectedMailboxId;
				AccountId ??= Source.PayoutAccountId;
				_resumeSource = null;
			}

			if ((_resumeMailbox ?? Mailbox?.Id) is { } mailboxId)
			{
				Mailbox = await api.GetMailboxAsync(mailboxId);
			}

			await LoadInboxAsync();

			Account = (await accounts).FirstOrDefault(account => account.Id == AccountId);

			if (Step == ConnectStep.Filter && Source is { FilterFormat: not FilterFormat.Gmail })
			{
				Filter = await api.GetSourceFilterAsync(Source.Id);
			}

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

	public void Use(ConnectedMailboxResponse mailbox)
	{
		Mailbox = mailbox;
		ForwardingConfirmed = false;
	}

	public Task<string?> ConnectForwardingAsync(string address, FilterFormat provider) =>
		RunAsync(async () =>
			Use(
				await api.ConnectMailboxAsync(
					new CreateConnectedMailboxRequest(
						address.Trim(),
						SelfHosted ? FilterFormat.Manual : provider
					)
				)
			)
		);

	/// <summary>
	/// Sends the owner to Google's consent screen and, when they grant
	/// read-only access, carries on with the mailbox it created. No password
	/// is typed on the phone. Null when connected or when they closed the
	/// sheet; otherwise the key of what went wrong.
	/// </summary>
	public async Task<string?> ConnectGmailAsync(string? loginHint)
	{
		try
		{
			var start = await api.AuthorizeGmailAsync(
				new GmailAuthorizeRequest(
					GmailConsent.ReturnPath,
					string.IsNullOrWhiteSpace(loginHint) ? null : loginHint.Trim()
				)
			);
			var outcome = await consent.RequestAsync(new Uri(start.Url));
			if (outcome.MailboxId is { } id)
			{
				Use(await api.GetMailboxAsync(id));
				return null;
			}

			return outcome.Error is { } error ? $"connect.direct.errors.{error}" : null;
		}
		catch (ApiException failure)
			when (failure.Status == System.Net.HttpStatusCode.NotImplemented)
		{
			return "connect.direct.errors.disabled";
		}
		catch (ApiUnavailableException)
		{
			return "common.unavailableBody";
		}
	}

	public Task<string?> CreateSourceAsync(
		string name,
		string sender,
		string keywords,
		string? amountLabel
	) =>
		RunAsync(async () =>
		{
			var words = keywords
				.Split(
					[',', '\n'],
					StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
				)
				.ToList();

			var direct = Mailbox!.Method == MailboxMethod.Direct;
			Source = await api.CreateSourceAsync(
				new CreateNotificationSourceRequest(
					Mailbox.Id,
					name.Trim(),
					sender.Trim(),
					words.Count > 0 ? words : null,
					SelfHosted || direct ? FilterFormat.Manual : Mailbox.Provider,
					amountLabel,
					PayoutAccountId: AccountId
				)
			);
			ProbeSent = false;
		});

	public Task<string?> SendProbeAsync() =>
		RunAsync(async () =>
		{
			Source = await api.SendProbeAsync(Source!.Id);
			ProbeSent = true;
		});

	/// <summary>"I pasted it." Nothing on our side can check; the flow simply moves on.</summary>
	public void ConfirmForwarding() => ForwardingConfirmed = true;

	/// <summary>Back to the filter from the check, to fix it and send the probe again.</summary>
	public void BackToFilter() => ProbeSent = false;

	/// <summary>Another bank on the same mailbox skips Google's step — the mailbox passed it.</summary>
	public void AnotherBank()
	{
		Source = null;
		ForwardingConfirmed = true;
		ProbeSent = false;
	}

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
		catch (ApiException)
		{
			return "connect.bank.invalid";
		}
	}
}
