using StoCash.Application.Messaging;

namespace StoCash.Application.Abstractions;

/// <summary>
/// New matching mail from every inbox a customer connected directly. Separate
/// from <see cref="IMailboxEmailReceiver"/>, which reads the one operational
/// mailbox: these are many, short-lived, and each owned by someone else.
///
/// Like the operational mailbox, reading moves no inbox's boundary: the
/// batch's acknowledgement does (<see cref="ReceivedBatch"/>).
/// </summary>
public interface IDirectMailboxReceiver
{
	Task<ReceivedBatch> ReceiveAsync(CancellationToken cancellationToken = default);
}
