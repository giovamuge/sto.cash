namespace StoCash.Worker;

/// <summary>
/// The process exit-code contract. systemd reports anything non-zero as a
/// failed unit, so these are what `systemctl status` and `journalctl` surface
/// — they are part of the operational interface, not an implementation
/// detail, and must stay stable.
/// </summary>
public enum WorkerExitCode
{
	/// <summary>The run completed, or there was nothing to do.</summary>
	Success = 0,

	/// <summary>The job threw. The exception is logged before exiting.</summary>
	Failure = 1,

	/// <summary>The mailbox did not answer within Email:Imap:CycleTimeout.</summary>
	Timeout = 2,

	/// <summary>The process was asked to stop (SIGTERM, systemd stop, docker stop).</summary>
	Cancelled = 3,

	/// <summary>
	/// The host could not even be built — bad configuration, unreachable
	/// database, missing connection string.
	/// </summary>
	StartupError = 4,

	/// <summary>A command was given arguments it cannot use, such as an unknown account.</summary>
	InvalidArguments = 5,
}
