using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;

namespace StoCash.Application.Abstractions;

/// <summary>
/// Pull-style port: actively connects to a mailbox and fetches messages that
/// have not been processed yet, as opposed to <see cref="IEmailReceiver"/>,
/// which only transforms an already-obtained message.
///
/// Reading moves no checkpoint: the batch's acknowledgement does, after the
/// messages were processed (<see cref="ReceivedBatch"/>).
/// </summary>
public interface IMailboxEmailReceiver
{
	Task<ReceivedBatch> ReceiveNewMessagesAsync(
		CycleScope scope,
		CancellationToken cancellationToken = default
	);
}
