using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

public enum ConnectStep
{
	Email,
	Banks,
	Forward,
	Filter,
	Verify,
	Done,
}

/// <summary>What the flow knows; everything but the two flags comes from the server.</summary>
/// <param name="Sources">The banks on this mailbox.</param>
/// <param name="ForwardingConfirmed">The user said they confirmed on Google — nothing on our side can tell.</param>
/// <param name="ProbeSent">The user said the filter is imported and a probe went out.</param>
public sealed record ConnectState(
	bool SelfHosted,
	ConnectedMailboxResponse? Mailbox,
	IReadOnlyList<NotificationSourceResponse> Sources,
	bool ForwardingConfirmed,
	bool ProbeSent
);

/// <summary>
/// Which step of connecting an email to show — the same function as the web
/// console's email/connect/resolve-step.ts, so leaving the flow on one and
/// resuming it on the other lands on the same step. Banks come before
/// forwarding so the first filter carries all of them; Google's confirmation
/// comes before the filter, because Gmail forwards nothing to an unconfirmed
/// address; the probe that comes back connects the mailbox and every bank.
/// </summary>
public static class ConnectFlow
{
	public static ConnectStep Resolve(ConnectState state)
	{
		if (state.Mailbox is not { } mailbox)
		{
			return ConnectStep.Email;
		}

		if (state.Sources.Count == 0)
		{
			return ConnectStep.Banks;
		}

		if (
			state.SelfHosted
			|| mailbox.Method == MailboxMethod.Direct
			|| mailbox.State == EmailConnectionState.Connected
		)
		{
			return ConnectStep.Done;
		}

		if (mailbox.Provider == FilterFormat.Gmail && !state.ForwardingConfirmed)
		{
			return ConnectStep.Forward;
		}

		return state.ProbeSent ? ConnectStep.Verify : ConnectStep.Filter;
	}

	/// <summary>The steps a given setup goes through, for the progress bar.</summary>
	public static IReadOnlyList<ConnectStep> Steps(bool selfHosted, FilterFormat? provider) =>
		selfHosted ? [ConnectStep.Email, ConnectStep.Banks, ConnectStep.Done]
		: provider == FilterFormat.Gmail
			?
			[
				ConnectStep.Email,
				ConnectStep.Banks,
				ConnectStep.Forward,
				ConnectStep.Filter,
				ConnectStep.Verify,
			]
		: [ConnectStep.Email, ConnectStep.Banks, ConnectStep.Filter, ConnectStep.Verify];
}
