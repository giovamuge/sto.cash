using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Collections;
using StoCash.Application.Schedules;

namespace StoCash.Application.Tests;

/// <summary>
/// The collection job wired as the worker wires it, over a real SQLite
/// database, a fake clock and a fake mail server.
/// </summary>
internal sealed class CollectionFixture : IAsyncDisposable
{
	private readonly SqliteTestDatabase _database;
	private readonly SqliteAuthTestDatabase _auth;

	private CollectionFixture(SqliteAuthTestDatabase auth)
	{
		_database = new SqliteTestDatabase(Saves);
		_auth = auth;
		var users = new UserStore(auth.Connections);
		var collection = Options.Create(new CollectionOptions());
		var auths = Options.Create(new AuthOptions { PublicBaseUrl = "https://sto.cash" });

		Payments = new PaymentService(
			_database.Context,
			Time,
			Options.Create(new PaymentOptions())
		);
		var issuer = new OccurrenceIssuer(Payments, TestPlans.Service(_database.Context, Time));
		Schedules = new ScheduleService(_database.Context, issuer, Time, collection);
		Runner = new CollectionRunner(
			_database.Context,
			issuer,
			new NoticeDispatcher(
				_database.Context,
				users,
				new NoticeComposer(auths),
				Mail,
				Time,
				NullLogger<NoticeDispatcher>.Instance
			),
			Time,
			collection,
			NullLogger<CollectionRunner>.Instance
		);
		Users = users;
	}

	internal static async Task<CollectionFixture> CreateAsync()
	{
		var fixture = new CollectionFixture(await SqliteAuthTestDatabase.CreateAsync());
		var owner = User.Register(
			"anna@example.com",
			"Anna Rossi",
			"hash",
			fixture.Time.GetUtcNow()
		);
		await fixture.Users.AddAsync(owner);
		fixture.Owner = owner.Id;
		return fixture;
	}

	internal FakeTimeProvider Time { get; } =
		new(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));
	internal FakeEmailSender Mail { get; } = new();
	internal SaveCounter Saves { get; } = new();
	internal PaymentService Payments { get; }
	internal ScheduleService Schedules { get; }
	internal CollectionRunner Runner { get; }
	internal UserStore Users { get; }
	internal Guid Owner { get; private set; }
	internal StoCashDbContext Context => _database.Context;

	/// <summary>Advances the clock a day at a time, running the job each morning.</summary>
	internal async Task RunDailyUntilAsync(DateOnly last)
	{
		while (DateOnly.FromDateTime(Time.GetUtcNow().UtcDateTime) <= last)
		{
			await Runner.RunOnceAsync();
			Time.Advance(TimeSpan.FromDays(1));
		}
	}

	public async ValueTask DisposeAsync()
	{
		_database.Dispose();
		await _auth.DisposeAsync();
	}
}
