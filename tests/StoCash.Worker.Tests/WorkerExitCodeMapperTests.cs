namespace StoCash.Worker.Tests;

/// <summary>
/// The exit code is the worker's whole operational interface: it is what
/// systemd reports and what an operator sees in `systemctl status`. These pin
/// the contract so a refactor cannot silently turn a failure into a success.
/// </summary>
public class WorkerExitCodeMapperTests
{
	[Fact]
	public void CompletedRun_IsSuccess()
	{
		var exitCode = WorkerExitCodeMapper.FromOutcome(EmailIngestionOutcome.Completed(3, 3));

		Assert.Equal(WorkerExitCode.Success, exitCode);
		Assert.Equal(0, (int)exitCode);
	}

	[Fact]
	public void DisabledIngestion_IsSuccess()
	{
		// Nothing to do is not a failure: an instance with ingestion switched
		// off must not show a permanently failing unit.
		Assert.Equal(
			WorkerExitCode.Success,
			WorkerExitCodeMapper.FromOutcome(EmailIngestionOutcome.Disabled())
		);
	}

	[Fact]
	public void TimedOutRun_IsTimeout_AndNonZero()
	{
		var exitCode = WorkerExitCodeMapper.FromOutcome(EmailIngestionOutcome.TimedOut());

		Assert.Equal(WorkerExitCode.Timeout, exitCode);
		Assert.NotEqual(0, (int)exitCode);
	}

	[Fact]
	public void Failure_IsNonZero()
	{
		var exitCode = WorkerExitCodeMapper.FromException(
			new InvalidOperationException("IMAP exploded"),
			cancellationRequested: false
		);

		Assert.Equal(WorkerExitCode.Failure, exitCode);
		Assert.NotEqual(0, (int)exitCode);
	}

	[Fact]
	public void RequestedCancellation_IsCancelled()
	{
		// SIGTERM from systemd or `docker stop` is an orderly wind-down.
		Assert.Equal(
			WorkerExitCode.Cancelled,
			WorkerExitCodeMapper.FromException(
				new OperationCanceledException(),
				cancellationRequested: true
			)
		);
	}

	[Fact]
	public void UnrequestedCancellation_IsFailure()
	{
		// Nobody asked to stop, so a cancellation here means something broke
		// (e.g. an internal timeout) and must not be reported as success.
		Assert.Equal(
			WorkerExitCode.Failure,
			WorkerExitCodeMapper.FromException(
				new OperationCanceledException(),
				cancellationRequested: false
			)
		);
	}

	[Theory]
	[InlineData(WorkerExitCode.Success, 0)]
	[InlineData(WorkerExitCode.Failure, 1)]
	[InlineData(WorkerExitCode.Timeout, 2)]
	[InlineData(WorkerExitCode.Cancelled, 3)]
	[InlineData(WorkerExitCode.StartupError, 4)]
	public void ExitCodeValues_AreStable(WorkerExitCode exitCode, int expected)
	{
		// Documented in deploy/README.md and relied on by operators reading
		// `systemctl status`. Changing a value is a breaking change.
		Assert.Equal(expected, (int)exitCode);
	}
}
