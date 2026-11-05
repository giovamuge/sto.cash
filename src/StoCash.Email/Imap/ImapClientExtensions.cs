using MailKit.Net.Imap;

namespace StoCash.Email.Imap;

public static class ImapClientExtensions
{
	/// <summary>
	/// Says goodbye to a connection that is about to be discarded, without ever
	/// letting that outlast the caller. MailKit's <c>DisconnectAsync</c> given
	/// no token waits out its own two-minute network timeout on a dead
	/// connection — exactly the kind this runs for — which would swallow the
	/// run's CycleTimeout and a SIGTERM alike. Failure and cancellation are both
	/// ignored: the client is disposed straight afterwards, and a cancelled
	/// caller finds out on its own next call.
	/// </summary>
	public static async Task DisconnectQuietlyAsync(
		this ImapClient client,
		TimeSpan timeout,
		CancellationToken cancellationToken
	)
	{
		if (!client.IsConnected)
		{
			return;
		}

		using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		bounded.CancelAfter(timeout);

		try
		{
			await client.DisconnectAsync(quit: true, bounded.Token);
		}
		catch
		{
			// Best-effort: this connection is being discarded anyway.
		}
	}
}
