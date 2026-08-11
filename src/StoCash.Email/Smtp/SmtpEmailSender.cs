using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Email.Configuration;
using StoCash.Email.Security;

namespace StoCash.Email.Smtp;

/// <summary>
/// Generic SMTP sender for the mailbox StoCash operates. Provider-agnostic:
/// works with Gmail (app password) or any other SMTP server via plain
/// configuration, using the SMTP protocol directly (no vendor API).
/// </summary>
public sealed class SmtpEmailSender(
	IOptions<SmtpSenderOptions> options,
	ILogger<SmtpEmailSender> logger
) : IEmailSender
{
	public async Task SendAsync(
		OutgoingEmailMessage message,
		CancellationToken cancellationToken = default
	)
	{
		var settings = options.Value;

		var mime = new MimeMessage();
		mime.From.Add(MailboxAddress.Parse(settings.FromAddress));
		mime.To.Add(MailboxAddress.Parse(message.To));
		mime.Subject = message.Subject;
		mime.Body = new TextPart("plain") { Text = message.Body };

		using var client = new SmtpClient
		{
			ServerCertificateValidationCallback = MailTlsCertificateValidation.Create(
				settings.Host,
				logger
			),
		};

		await client.ConnectAsync(
			settings.Host,
			settings.Port,
			settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto,
			cancellationToken
		);
		await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
		await client.SendAsync(mime, cancellationToken);
		await client.DisconnectAsync(quit: true, cancellationToken);
	}
}
