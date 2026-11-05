using System.Runtime.InteropServices;

namespace StoCash.Infrastructure.Configuration;

/// <summary>
/// SIGTERM (systemd stop, `docker stop`) and SIGINT (Ctrl+C) as a
/// <see cref="CancellationToken"/>, for work an entry point does outside the
/// generic host's own lifetime: the worker's whole run, and the API's startup
/// migration before <c>app.Run()</c> has registered its console lifetime.
/// Without a handler the runtime ends the process on the spot, mid-statement,
/// with nothing logged.
///
/// The first signal asks politely: the token is cancelled and the process is
/// left to wind down. A second one is somebody insisting, so it is not
/// swallowed — it gets the runtime's default, which ends the process — and a
/// stop that cannot be honoured quickly (a single long statement, say) can
/// still be forced.
///
/// Registered through <see cref="PosixSignalRegistration"/> rather than
/// <c>ProcessExit</c>: the latter fires during shutdown, after the source has
/// already been disposed, which turns a clean exit into an
/// <see cref="ObjectDisposedException"/> crash. The registrations are disposed
/// before the source, so no handler can outlive what it cancels.
/// </summary>
public sealed class ShutdownSignal : IDisposable
{
	private readonly CancellationTokenSource _source = new();
	private readonly PosixSignalRegistration _sigterm;
	private readonly PosixSignalRegistration _sigint;

	public ShutdownSignal()
	{
		_sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Cancel);
		_sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, Cancel);
	}

	public CancellationToken Token => _source.Token;

	private void Cancel(PosixSignalContext context)
	{
		context.Cancel = !_source.IsCancellationRequested;
		_source.Cancel();
	}

	public void Dispose()
	{
		_sigterm.Dispose();
		_sigint.Dispose();
		_source.Dispose();
	}
}
