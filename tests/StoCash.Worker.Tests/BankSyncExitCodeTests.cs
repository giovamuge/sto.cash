using StoCash.Application.Banking;

namespace StoCash.Worker.Tests;

public sealed class BankSyncExitCodeTests
{
	/// <summary>The owner renews an ended consent; the unit has nothing to fix.</summary>
	[Fact]
	public void Ended_consents_and_no_application_are_not_failures()
	{
		Assert.Equal(
			WorkerExitCode.Success,
			WorkerExitCodeMapper.FromOutcome(new BankSyncOutcome(Read: 2, Ended: 1))
		);
		Assert.Equal(
			WorkerExitCode.Success,
			WorkerExitCodeMapper.FromOutcome(BankSyncOutcome.NotConfigured)
		);
	}

	[Fact]
	public void An_account_the_bank_would_not_read_fails_the_unit() =>
		Assert.Equal(
			WorkerExitCode.Failure,
			WorkerExitCodeMapper.FromOutcome(new BankSyncOutcome(Read: 1, Failed: 1))
		);
}
