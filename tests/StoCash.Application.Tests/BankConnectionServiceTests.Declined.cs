namespace StoCash.Application.Tests;

/// <summary>Coming back from the bank without a connection still returns the owner to where they started.</summary>
public sealed partial class BankConnectionServiceTests
{
	[Fact]
	public async Task Declining_at_the_bank_returns_to_the_start_and_spends_the_state()
	{
		var state = await StartAsync();

		var declined = await Service().DeclineAsync(state);
		var late = await Service().CompleteAsync("code", state);

		Assert.Equal(BankConnectStatus.Declined, declined.Status);
		Assert.Equal("/accounts", declined.ReturnUrl);
		Assert.Equal(BankConnectStatus.InvalidState, late.Status);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("bc_forged")]
	public async Task Declining_with_no_known_state_says_nothing_more(string? state)
	{
		var outcome = await Service().DeclineAsync(state);

		Assert.Equal(new BankConnectOutcome(BankConnectStatus.Declined), outcome);
	}
}
