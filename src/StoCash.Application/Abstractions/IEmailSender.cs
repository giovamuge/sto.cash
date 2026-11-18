using StoCash.Application.Messaging;

namespace StoCash.Application.Abstractions;

/// <summary>Outbound email port. Implemented by SmtpEmailSender or ResendEmailSender, whichever is configured.</summary>
public interface IEmailSender
{
	Task SendAsync(OutgoingEmailMessage message, CancellationToken cancellationToken = default);
}
