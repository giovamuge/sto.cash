using StoCash.Application.Messaging;

namespace StoCash.Application.Abstractions;

/// <summary>
/// Push-style port: turns a raw, transport-specific message that has already
/// been handed to StoCash into a transport-agnostic
/// <see cref="EmailMessage"/>. Implemented by TestEmailReceiver today, by a
/// webhook receiver later.
/// </summary>
public interface IEmailReceiver
{
	EmailMessage Receive(RawEmailInput input);
}
