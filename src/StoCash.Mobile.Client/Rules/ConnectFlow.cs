using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

public enum ConnectStep
{
	Email,
	Forward,
	Bank,
	Filter,
	Verify,
	Done,
}

/// <summary>What the flow knows; everything but the two flags comes from the server.</summary>
/// <param name="ForwardingConfirmed">The user said they pasted Google's code — nothing on our side can tell.</param>
/// <param name="ProbeSent">The user said the filter is imported and a probe went out.</param>
public sealed record ConnectState(
	bool SelfHosted,
	ConnectedMailboxResponse? Mailbox,
	NotificationSourceResponse? Source,
	bool ForwardingConfirmed,
	bool ProbeSent
);

/// <summary>
/// Which step of connecting a bank to show — the same function as the web
/// console's resolve-step.ts, so leaving the flow on one and resuming it on the
/// other lands on the same step. The order is the one Google imposes: the
/// forwarding address is confirmed before a filter can forward to it, and the
/// probe only makes sense once a filter exists to carry it. A direct
/// connection skips all three, having been proven by its login.
/// </summary>
public static class ConnectFlow
{
	public static ConnectStep Resolve(ConnectState state)
	{
		if (state.Mailbox is not { } mailbox)
		{
			return ConnectStep.Email;
		}

		if (mailbox.Method == MailboxMethod.Direct)
		{
			return state.Source is null ? ConnectStep.Bank : ConnectStep.Done;
		}

		if (state.Source is { } source)
		{
			return source.State == EmailConnectionState.Connected ? ConnectStep.Done
				: state.ProbeSent ? ConnectStep.Verify
				: ConnectStep.Filter;
		}

		var needsForwarding =
			!state.SelfHosted
			&& mailbox.Provider == FilterFormat.Gmail
			&& mailbox.State != EmailConnectionState.Connected
			&& !state.ForwardingConfirmed;

		return needsForwarding ? ConnectStep.Forward : ConnectStep.Bank;
	}

	/// <summary>The steps a given setup goes through, for the progress bar.</summary>
	public static IReadOnlyList<ConnectStep> Steps(
		bool selfHosted,
		FilterFormat? provider,
		bool direct
	) =>
		selfHosted || direct ? [ConnectStep.Email, ConnectStep.Bank, ConnectStep.Done]
		: provider == FilterFormat.Gmail
			?
			[
				ConnectStep.Email,
				ConnectStep.Forward,
				ConnectStep.Bank,
				ConnectStep.Filter,
				ConnectStep.Verify,
			]
		: [ConnectStep.Email, ConnectStep.Bank, ConnectStep.Filter, ConnectStep.Verify];
}
