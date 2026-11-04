using MailKit.Net.Imap;
using StoCash.Email.Imap;

namespace StoCash.Email.Tests;

/// <summary>
/// The reconnect path says goodbye to a connection that has just misbehaved,
/// which is the one connection likely to never answer. A stalled LOGOUT must
/// not hold the run past its CycleTimeout or past a SIGTERM.
/// </summary>
public class ImapClientDisconnectTests
{
	private static readonly TimeSpan NeverReturnedWithin = TimeSpan.FromSeconds(10);

	[Fact]
	public async Task A_server_that_never_answers_is_given_up_on_after_the_timeout()
	{
		using var client = new StalledClient();

		await client
			.DisconnectQuietlyAsync(TimeSpan.FromMilliseconds(50), CancellationToken.None)
			.WaitAsync(NeverReturnedWithin);

		Assert.Equal(1, client.DisconnectCalls);
	}

	[Fact]
	public async Task The_callers_token_ends_it_well_before_the_timeout()
	{
		using var client = new StalledClient();
		using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

		await client
			.DisconnectQuietlyAsync(TimeSpan.FromMinutes(2), stop.Token)
			.WaitAsync(NeverReturnedWithin);

		Assert.Equal(1, client.DisconnectCalls);
	}

	[Fact]
	public async Task A_failing_disconnect_is_swallowed()
	{
		using var client = new StalledClient(connected: true, fault: new IOException("reset"));

		await client.DisconnectQuietlyAsync(TimeSpan.FromSeconds(1), CancellationToken.None);

		Assert.Equal(1, client.DisconnectCalls);
	}

	[Fact]
	public async Task A_connection_already_gone_is_left_alone()
	{
		using var client = new StalledClient(connected: false);

		await client.DisconnectQuietlyAsync(TimeSpan.FromSeconds(1), CancellationToken.None);

		Assert.Equal(0, client.DisconnectCalls);
	}

	/// <summary>A connected client whose LOGOUT hangs until cancelled, or fails.</summary>
	private sealed class StalledClient(bool connected = true, Exception? fault = null) : ImapClient
	{
		public int DisconnectCalls { get; private set; }

		public override bool IsConnected => connected;

		public override async Task DisconnectAsync(
			bool quit,
			CancellationToken cancellationToken = default
		)
		{
			DisconnectCalls++;

			if (fault is not null)
			{
				throw fault;
			}

			// Qualified: ImapClient.Timeout (an int) shadows System.Threading.Timeout here.
			await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
		}
	}
}
