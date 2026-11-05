using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// Connecting an email: the step the flow resumes on, the kind of mail, and
/// how an account's bank stands — the console's rules, held to its tests.
/// </summary>
public class ConnectFlowTests
{
	private static ConnectedMailboxResponse Mailbox(
		MailboxMethod method = MailboxMethod.Forwarding,
		EmailConnectionState state = EmailConnectionState.Pending,
		FilterFormat provider = FilterFormat.Gmail
	) =>
		new(
			Guid.NewGuid(),
			"a@gmail.com",
			provider,
			method,
			"x@in",
			state,
			null,
			null,
			false,
			[],
			default,
			null
		);

	private static NotificationSourceResponse Source(
		EmailConnectionState state,
		DateTimeOffset? firstNotificationAt = null
	) =>
		new(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"B",
			"@b.it",
			[],
			FilterFormat.Gmail,
			null,
			null,
			null,
			state,
			default,
			null,
			firstNotificationAt
		);

	private static ConnectStep Step(
		ConnectedMailboxResponse? mailbox,
		bool confirmed = false,
		bool probe = false,
		bool selfHosted = false
	) => ConnectFlow.Resolve(new ConnectState(selfHosted, mailbox, confirmed, probe));

	[Fact]
	public void The_connect_flow_needs_no_bank()
	{
		Assert.Equal(ConnectStep.Email, Step(null));
		Assert.Equal(ConnectStep.Forward, Step(Mailbox()));
		Assert.Equal(ConnectStep.Filter, Step(Mailbox(), confirmed: true));
		Assert.Equal(ConnectStep.Filter, Step(Mailbox(provider: FilterFormat.Sieve)));
		Assert.Equal(ConnectStep.Verify, Step(Mailbox(), confirmed: true, probe: true));
		Assert.Equal(ConnectStep.Done, Step(Mailbox(state: EmailConnectionState.Connected)));
		Assert.Equal(ConnectStep.Done, Step(Mailbox(), selfHosted: true));
		Assert.Equal(
			[ConnectStep.Email, ConnectStep.Done],
			ConnectFlow.Steps(true, FilterFormat.Gmail)
		);
	}

	[Fact]
	public void The_kind_of_mail_is_guessed_and_read_back_from_the_address()
	{
		Assert.Equal(ForwardingKind.Gmail, ForwardingKinds.Guess("Mario@Gmail.com"));
		Assert.Equal(ForwardingKind.Outlook, ForwardingKinds.Guess("mario@hotmail.it"));
		Assert.Equal(ForwardingKind.Other, ForwardingKinds.Guess("mario@studio.it"));
		Assert.Equal(FilterFormat.Manual, ForwardingKinds.FormatOf(ForwardingKind.Outlook));
		Assert.Equal(
			ForwardingKind.Outlook,
			ForwardingKinds.Of(
				Mailbox(provider: FilterFormat.Manual) with
				{
					Address = "m@outlook.com",
				}
			)
		);
	}

	[Fact]
	public void A_bank_receives_only_once_its_own_mail_came_through()
	{
		var connected = Mailbox(state: EmailConnectionState.Connected);

		Assert.Equal(
			BankStatus.Setup,
			BankStatuses.Of(Source(EmailConnectionState.Pending), Mailbox())
		);
		Assert.Equal(
			BankStatus.Waiting,
			BankStatuses.Of(Source(EmailConnectionState.Connected), connected)
		);
		Assert.Equal(
			BankStatus.Receiving,
			BankStatuses.Of(
				Source(EmailConnectionState.Connected, DateTimeOffset.UnixEpoch),
				connected
			)
		);
	}
}
