namespace StoCash.Application.Tests;

/// <summary>Ending a connection, and a deployment with no bank feed.</summary>
public sealed partial class BankConnectionServiceTests
{
	[Fact]
	public async Task Disconnecting_the_last_account_of_a_consent_closes_its_session()
	{
		await Service().CompleteAsync("code", await StartAsync());
		var connection = Assert.Single(_database.Context.BankConnections);

		Assert.False(await Service().DisconnectAsync(Guid.NewGuid(), connection.Id));
		Assert.True(await Service().DisconnectAsync(Owner, connection.Id));

		Assert.Equal(["session-1"], _feed.Closed);
		Assert.False(_database.Context.BankConnections.Single().IsConnected);
	}

	[Fact]
	public async Task Nothing_is_offered_without_an_application()
	{
		_feed.IsConfigured = false;

		Assert.Null(await Service().StartAsync(Owner, "Intesa Sanpaolo", "IT", null));
		Assert.Empty(await Service().ListInstitutionsAsync("IT"));
	}
}
