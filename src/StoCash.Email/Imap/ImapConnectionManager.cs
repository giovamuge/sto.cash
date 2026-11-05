using System.Net.Sockets;
using MailKit.Net.Imap;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Email.Configuration;
using StoCash.Email.Security;

namespace StoCash.Email.Imap;

/// <summary>
/// Owns the one persistent, authenticated <see cref="ImapClient"/> shared
/// across poll cycles. Connecting and authenticating is real, non-trivial work
/// against the mail server, and redoing it every cycle is wasted round-trips
/// for no benefit, so a cycle reuses the live connection and only reconnects
/// when it actually has to (never connected, server dropped it, or a command
/// failed with a connection-level error).
///
/// Access is serialized with a semaphore: <see cref="ImapClient"/> is not safe
/// for concurrent use.
/// </summary>
public sealed class ImapConnectionManager(
	IOptions<ImapReceiverOptions> options,
	ILogger<ImapConnectionManager> logger
) : IDisposable
{
	/// <summary>
	/// How long a courtesy LOGOUT may take before the connection is simply
	/// dropped. A reply is one round-trip; anything longer means the server is
	/// not going to give one.
	/// </summary>
	private static readonly TimeSpan DisconnectTimeout = TimeSpan.FromSeconds(5);

	private readonly SemaphoreSlim _gate = new(1, 1);
	private ImapClient? _client;

	/// <summary>
	/// Runs one operation against a connected client, retrying it exactly once
	/// on a fresh connection if the existing one turned out to be stale.
	/// </summary>
	public async Task<TResult> ExecuteAsync<TResult>(
		Func<ImapClient, CancellationToken, Task<TResult>> operation,
		CancellationToken cancellationToken
	)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			try
			{
				var client = await GetConnectedClientAsync(cancellationToken);
				return await operation(client, cancellationToken);
			}
			catch (Exception ex) when (IsConnectionFault(ex))
			{
				logger.LogWarning(
					ex,
					"IMAP connection to {Host} looked stale, reconnecting once",
					options.Value.Host
				);

				await DisposeClientAsync(cancellationToken);
				var client = await GetConnectedClientAsync(cancellationToken);
				return await operation(client, cancellationToken);
			}
		}
		finally
		{
			_gate.Release();
		}
	}

	private static bool IsConnectionFault(Exception ex) =>
		ex is IOException or SocketException or ImapProtocolException or ObjectDisposedException;

	private async Task<ImapClient> GetConnectedClientAsync(CancellationToken cancellationToken)
	{
		if (_client is { IsConnected: true, IsAuthenticated: true })
		{
			return _client;
		}

		await DisposeClientAsync(cancellationToken);

		var settings = options.Value;
		var client = new ImapClient
		{
			ServerCertificateValidationCallback = MailTlsCertificateValidation.Create(
				settings.Host,
				logger
			),
		};

		await client.ConnectAsync(
			settings.Host,
			settings.Port,
			settings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls,
			cancellationToken
		);
		await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);

		_client = client;
		return client;
	}

	private async Task DisposeClientAsync(CancellationToken cancellationToken)
	{
		if (_client is null)
		{
			return;
		}

		await _client.DisconnectQuietlyAsync(DisconnectTimeout, cancellationToken);

		_client.Dispose();
		_client = null;
	}

	public void Dispose()
	{
		_client?.Dispose();
		_gate.Dispose();
	}
}
