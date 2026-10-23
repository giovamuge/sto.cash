using StoCash.Application.Collections;

namespace StoCash.Worker.Tests;

public class CollectionExitCodeTests
{
	[Fact]
	public void A_run_with_nothing_refused_succeeds_even_if_it_sent_nothing() =>
		Assert.Equal(
			WorkerExitCode.Success,
			WorkerExitCodeMapper.FromOutcome(new CollectionOutcome(0, 0, 0))
		);

	[Fact]
	public void A_refused_email_fails_the_unit_so_systemd_shows_it() =>
		Assert.Equal(
			WorkerExitCode.Failure,
			WorkerExitCodeMapper.FromOutcome(new CollectionOutcome(1, 4, 1))
		);
}
