using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;

namespace StoCash.Email.Receiving;

/// <summary>
/// Development/test receiver that accepts an already-forwarded message as-is,
/// without connecting to any real mailbox or protocol.
/// </summary>
public sealed class TestEmailReceiver : IEmailReceiver
{
	public EmailMessage Receive(RawEmailInput input) =>
		new(input.From, input.Subject, input.Body, input.ReceivedAt, input.DeliveredTo);
}
