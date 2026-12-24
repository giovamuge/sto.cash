using System.Text;

namespace StoCash.Application.Tests;

/// <summary>
/// Connecting a bank account with the owner's consent at their bank: one row
/// per account, the session sealed, the state good once, and a renewal that
/// never reads an account twice.
/// </summary>
public sealed partial class BankConnectionServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeBankFeed _feed = new();

	public void Dispose() => _database.Dispose();

	private BankConnectionService Service() => TestBanks.Service(_database.Context, _time, _feed);

	private async Task<string> StartAsync()
	{
		var url = await Service().StartAsync(Owner, "intesa sanpaolo", "it", "/accounts");
		Assert.NotNull(url);
		return _feed.LastState!;
	}

	[Fact]
	public async Task Consenting_connects_every_account_with_the_session_sealed()
	{
		_feed.Session = _feed.Session! with
		{
			Accounts =
			[
				new BankAccount("uid-1", "IT60X0542811101000000123456", "Conto", "EUR"),
				new BankAccount("uid-2", null, null, "EUR"),
			],
		};
		var state = await StartAsync();

		var outcome = await Service().CompleteAsync("code", state);

		Assert.Equal(BankConnectStatus.Connected, outcome.Status);
		Assert.Equal("/accounts", outcome.ReturnUrl);
		Assert.Equal(2, outcome.Accounts);
		var connections = _database.Context.BankConnections.ToList();
		Assert.Equal(2, connections.Count);
		Assert.Single(connections.Select(connection => connection.ConsentId).Distinct());
		Assert.All(
			connections,
			connection =>
			{
				Assert.Equal(Owner, connection.OwnerUserId);
				Assert.DoesNotContain(
					"session-1",
					Encoding.UTF8.GetString(connection.ProtectedSession)
				);
				Assert.Equal(
					"session-1",
					TestBanks.Protector.Unprotect(connection.ProtectedSession)
				);
			}
		);
	}

	[Fact]
	public async Task The_consent_asked_for_is_no_longer_than_the_bank_allows()
	{
		_feed.Institutions[0] = FakeBankFeed.Intesa with { MaxConsentDays = 90 };

		await StartAsync();

		Assert.Equal(_time.GetUtcNow().AddDays(90), _feed.LastValidUntil);
	}

	[Fact]
	public async Task A_bank_that_is_not_listed_is_refused() =>
		Assert.Null(await Service().StartAsync(Owner, "Banca Inventata", "IT", null));

	[Fact]
	public async Task A_state_works_once()
	{
		var state = await StartAsync();
		await Service().CompleteAsync("code", state);

		var again = await Service().CompleteAsync("code", state);

		Assert.Equal(BankConnectStatus.InvalidState, again.Status);
		Assert.Single(_database.Context.BankConnections);
	}

	[Fact]
	public async Task A_state_past_its_lifetime_is_refused()
	{
		var state = await StartAsync();
		_time.Advance(TimeSpan.FromMinutes(16));

		Assert.Equal(
			BankConnectStatus.InvalidState,
			(await Service().CompleteAsync("code", state)).Status
		);
	}

	[Fact]
	public async Task A_code_the_bank_refuses_connects_nothing()
	{
		_feed.Session = null;
		var state = await StartAsync();

		var outcome = await Service().CompleteAsync("code", state);

		Assert.Equal(BankConnectStatus.Rejected, outcome.Status);
		Assert.Empty(_database.Context.BankConnections);
	}

	[Fact]
	public async Task Renewing_a_consent_replaces_the_account_rather_than_adding_it()
	{
		await Service().CompleteAsync("code", await StartAsync());
		_feed.Session = _feed.Session! with { SessionId = "session-2" };

		await Service().CompleteAsync("code", await StartAsync());

		var connected = Assert.Single(
			_database.Context.BankConnections.Where(connection => connection.DisconnectedAt == null)
		);
		Assert.Equal("session-2", TestBanks.Protector.Unprotect(connected.ProtectedSession));
	}
}
