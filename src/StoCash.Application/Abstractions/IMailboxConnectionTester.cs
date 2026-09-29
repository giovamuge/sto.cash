using StoCash.Application.Mailboxes;

namespace StoCash.Application.Abstractions;

/// <summary>
/// Logs in to a mailbox and opens its inbox, read-only, to prove a credential
/// works before anything is stored. Implemented in StoCash.Email over IMAP.
/// </summary>
public interface IMailboxConnectionTester
{
	Task<MailboxTestResult> TestAsync(
		DirectMailboxSettings settings,
		CancellationToken cancellationToken = default
	);
}
