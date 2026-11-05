using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

public enum ConnectStep
{
	Email,
	Forward,
	Filter,
	Verify,
	Done,
}

/// <summary>What the flow knows; everything but the two flags comes from the server.</summary>
/// <param name="ForwardingConfirmed">The user said they confirmed on Google — nothing on our side can tell.</param>
/// <param name="ProbeSent">The user said the filter is in place and a probe went out.</param>
public sealed record ConnectState(
	bool SelfHosted,
	ConnectedMailboxResponse? Mailbox,
	bool ForwardingConfirmed,
	bool ProbeSent
);

/// <summary>
/// Which step of connecting an email to show — the same function as the web
/// console's resolveStep (web/lib/mailboxes/resolve-step.ts), tested with the
/// same cases, so leaving the flow on one and
/// resuming it on the other lands on the same step. The email is connected on
/// its own, apart from any account: accounts are linked to it afterwards, each
/// from its own screen. Google's confirmation comes before the filter, because
/// Gmail forwards nothing to an unconfirmed address; the probe that comes back
/// connects the mailbox and every bank on it.
/// </summary>
public static class ConnectFlow
{
	public static ConnectStep Resolve(ConnectState state)
	{
		if (state.Mailbox is not { } mailbox)
		{
			return ConnectStep.Email;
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
		selfHosted ? [ConnectStep.Email, ConnectStep.Done]
		: provider == FilterFormat.Gmail
			? [ConnectStep.Email, ConnectStep.Forward, ConnectStep.Filter, ConnectStep.Verify]
		: [ConnectStep.Email, ConnectStep.Filter, ConnectStep.Verify];
}
