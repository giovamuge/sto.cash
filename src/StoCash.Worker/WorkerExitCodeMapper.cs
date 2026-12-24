using StoCash.Application.Banking;
using StoCash.Application.Collections;
using StoCash.Email.Ingestion;

namespace StoCash.Worker;

/// <summary>
/// The rules turning an ingestion result — or a failure — into the process
/// exit code systemd will report.
///
/// Kept as pure functions rather than buried in the job so the contract can be
/// asserted directly in tests: an exit code that silently changes meaning is
/// an operational regression that no integration test would catch.
/// </summary>
public static class WorkerExitCodeMapper
{
	public static WorkerExitCode FromOutcome(EmailIngestionOutcome outcome) =>
		outcome.Status switch
		{
			// Nothing to do is not a failure: an instance with ingestion
			// switched off must not show a permanently failing unit.
			EmailIngestionStatus.Completed or EmailIngestionStatus.Disabled =>
				WorkerExitCode.Success,
			EmailIngestionStatus.TimedOut => WorkerExitCode.Timeout,
			_ => WorkerExitCode.Failure,
		};

	/// <summary>
	/// An email the server refused is retried on the next run, but the unit
	/// still reports failure: a mail server that has stopped accepting is
	/// exactly what `systemctl --failed` should show.
	/// </summary>
	public static WorkerExitCode FromOutcome(CollectionOutcome outcome) =>
		outcome.Failed > 0 ? WorkerExitCode.Failure : WorkerExitCode.Success;

	/// <summary>
	/// An account the bank would not read is retried by the next run, but the
	/// unit reports it. A consent that ended is not a failure: the owner sees
	/// it disconnected and renews it. No bank feed configured is nothing to do.
	/// </summary>
	public static WorkerExitCode FromOutcome(BankSyncOutcome outcome) =>
		outcome.Failed > 0 ? WorkerExitCode.Failure : WorkerExitCode.Success;

	/// <summary>
	/// A cancellation the process asked for (SIGTERM, docker stop) is an
	/// orderly wind-down, not a fault. A cancellation nobody asked for is a
	/// genuine failure and must be reported as one.
	/// </summary>
	public static WorkerExitCode FromException(Exception exception, bool cancellationRequested) =>
		exception is OperationCanceledException && cancellationRequested
			? WorkerExitCode.Cancelled
			: WorkerExitCode.Failure;
}
