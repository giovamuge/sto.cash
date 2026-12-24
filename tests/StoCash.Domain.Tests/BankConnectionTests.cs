namespace StoCash.Domain.Tests;

/// <summary>A bank account read as evidence: when it may be read, and what is left when it is not.</summary>
public sealed class BankConnectionTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

	private static BankConnection Connection() =>
		BankConnection.Connect(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Intesa Sanpaolo",
			"it",
			"uid-1",
			"it60 x054 2811 1010 0000 0123 456",
			"Conto",
			"eur",
			[1, 2, 3],
			Now,
			Now.AddDays(180)
		);

	[Fact]
	public void Connecting_normalizes_what_the_bank_sent()
	{
		var connection = Connection();

		Assert.Equal("IT60X0542811101000000123456", connection.Iban);
		Assert.Equal("IT", connection.Country);
		Assert.Equal("EUR", connection.Currency);
		Assert.True(connection.IsConnected);
	}

	[Fact]
	public void A_session_that_is_not_encrypted_is_refused() =>
		Assert.Throws<ArgumentException>(() =>
			BankConnection.Connect(
				Guid.NewGuid(),
				Guid.NewGuid(),
				"Bank",
				"IT",
				"uid",
				null,
				null,
				"EUR",
				[],
				Now,
				Now.AddDays(1)
			)
		);

	[Fact]
	public void Reads_are_spaced_by_the_minimum_interval()
	{
		var connection = Connection();
		var interval = TimeSpan.FromHours(6);

		Assert.True(connection.IsDueForSync(Now, interval));
		connection.RecordSync(Now);
		Assert.False(connection.IsDueForSync(Now.AddHours(5), interval));
		Assert.True(connection.IsDueForSync(Now.AddHours(6), interval));
	}

	[Fact]
	public void Each_read_starts_a_lookback_before_the_last_one()
	{
		var connection = Connection();
		var lookback = TimeSpan.FromDays(5);

		Assert.Equal(new DateOnly(2026, 1, 5), connection.ReadFrom(lookback));
		connection.RecordSync(Now.AddDays(10));
		Assert.Equal(new DateOnly(2026, 1, 15), connection.ReadFrom(lookback));
	}

	[Fact]
	public void Disconnecting_drops_the_session_and_stops_reads()
	{
		var connection = Connection();

		Assert.True(connection.Disconnect(Now, BankDisconnectReason.ConsentRevoked));

		Assert.Empty(connection.ProtectedSession);
		Assert.Equal(BankDisconnectReason.ConsentRevoked, connection.DisconnectReason);
		Assert.False(connection.IsDueForSync(Now.AddDays(1), TimeSpan.Zero));
		Assert.False(connection.Disconnect(Now, BankDisconnectReason.Owner));
	}

	[Fact]
	public void A_consent_state_is_good_once_and_briefly()
	{
		var (authorization, state) = BankAuthorization.Issue(
			Guid.NewGuid(),
			"/accounts",
			Now,
			TimeSpan.FromMinutes(15)
		);

		Assert.StartsWith(CredentialToken.BankConsentPrefix, state);
		Assert.NotEqual(state, authorization.StateHash);
		Assert.False(authorization.TryConsume(Now.AddMinutes(15)));
		Assert.True(authorization.TryConsume(Now.AddMinutes(1)));
		Assert.False(authorization.TryConsume(Now.AddMinutes(2)));
	}
}
