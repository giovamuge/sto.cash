using MailKit.Net.Imap;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using StoCash.Application.Mailboxes;
using StoCash.Email.Security;

namespace StoCash.Email.Direct;

/// <summary>
/// One short-lived, authenticated connection to somebody's own inbox. Unlike
/// the operational mailbox, these are not kept open between runs: there may
/// be many of them, each idle for minutes, and a held connection per customer
/// is exactly the resident cost a small VPS cannot afford.
/// </summary>
public sealed class DirectImapClientFactory(ILogger<DirectImapClientFactory> logger)
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

	public async Task<ImapClient> ConnectAsync(
		DirectMailboxSettings settings,
		CancellationToken cancellationToken
	)
	{
		var client = new ImapClient
		{
			Timeout = (int)Timeout.TotalMilliseconds,
			ServerCertificateValidationCallback = MailTlsCertificateValidation.Create(
				settings.Host,
				logger
			),
		};

		try
		{
			await client.ConnectAsync(
				settings.Host,
				settings.Port,
				settings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls,
				cancellationToken
			);
			await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
			return client;
		}
		catch
		{
			client.Dispose();
			throw;
		}
	}
}
