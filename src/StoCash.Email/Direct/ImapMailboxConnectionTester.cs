using System.Net.Sockets;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;

namespace StoCash.Email.Direct;

/// <summary>
/// Proves a credential by doing exactly what polling will do: log in and open
/// the inbox read-only. Nothing is read, nothing is changed.
/// </summary>
public sealed class ImapMailboxConnectionTester(
	DirectImapClientFactory clients,
	ILogger<ImapMailboxConnectionTester> logger
) : IMailboxConnectionTester
{
	public async Task<MailboxTestResult> TestAsync(
		DirectMailboxSettings settings,
		CancellationToken cancellationToken = default
	)
	{
		try
		{
			using var client = await clients.ConnectAsync(settings, cancellationToken);
			await client.Inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);
			await client.DisconnectAsync(quit: true, cancellationToken);
			return MailboxTestResult.Connected;
		}
		catch (AuthenticationException)
		{
			return MailboxTestResult.AuthenticationFailed;
		}
		catch (Exception ex)
			when (ex
					is IOException
						or SocketException
						or ImapProtocolException
						or SslHandshakeException
						or TimeoutException
			)
		{
			// The settings object's ToString leaves the password out.
			logger.LogInformation(ex, "Direct mailbox {Mailbox} unreachable", settings);
			return MailboxTestResult.Unreachable;
		}
	}
}
