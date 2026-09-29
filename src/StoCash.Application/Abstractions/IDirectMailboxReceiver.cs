using StoCash.Application.Messaging;

namespace StoCash.Application.Abstractions;

/// <summary>
/// New matching mail from every inbox a customer connected directly. Separate
/// from <see cref="IMailboxEmailReceiver"/>, which reads the one operational
/// mailbox: these are many, short-lived, and each owned by someone else.
/// </summary>
public interface IDirectMailboxReceiver
{
	Task<IReadOnlyList<EmailMessage>> ReceiveAsync(CancellationToken cancellationToken = default);
}
