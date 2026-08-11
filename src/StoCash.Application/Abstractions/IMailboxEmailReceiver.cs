using StoCash.Application.Messaging;

namespace StoCash.Application.Abstractions;

/// <summary>
/// Pull-style port: actively connects to a mailbox and fetches messages that
/// have not been processed yet, as opposed to <see cref="IEmailReceiver"/>,
/// which only transforms an already-obtained message.
/// </summary>
public interface IMailboxEmailReceiver
{
	Task<IReadOnlyList<EmailMessage>> ReceiveNewMessagesAsync(
		CancellationToken cancellationToken = default
	);
}
