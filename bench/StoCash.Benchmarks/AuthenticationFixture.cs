using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Identity;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Benchmarks;

/// <summary>
/// An authenticator over a SQLite database on a real file, with one user, one
/// session and one API key.
///
/// A file rather than <c>:memory:</c>, because the cost of authenticating is
/// the round trips — each store opens its own pooled connection per call — and
/// an in-memory database has no file to open, no WAL to consult and no commit
/// to flush. WAL mode is set because that is how the API runs the database.
/// </summary>
internal sealed class AuthenticationFixture : IDisposable
{
	/// <summary>
	/// Longer than <see cref="AuthOptions.LastUsedResolution"/>, so that
	/// advancing the clock by it is what turns the conditional write on.
	/// </summary>
	public static readonly TimeSpan Step = TimeSpan.FromMinutes(6);

	private readonly string _directory;

	private AuthenticationFixture(string directory, SqliteConnectionFactory connections)
	{
		_directory = directory;
		Sessions = new UserSessionStore(connections);
		ApiClients = new ApiClientStore(connections);
		Users = new UserStore(connections);
		Authenticator = new TokenAuthenticator(
			Users,
			Sessions,
			ApiClients,
			Time,
			Options.Create(new AuthOptions())
		);
	}

	public FakeTimeProvider Time { get; } = new(SampleNotifications.ReceivedAt);

	public UserStore Users { get; }

	public UserSessionStore Sessions { get; }

	public ApiClientStore ApiClients { get; }

	public TokenAuthenticator Authenticator { get; }

	public string SessionToken { get; private set; } = string.Empty;

	public string ApiKey { get; private set; } = string.Empty;

	public static async Task<AuthenticationFixture> CreateAsync()
	{
		var directory = Path.Combine(Path.GetTempPath(), $"stocash-bench-{Guid.NewGuid():N}");
		Directory.CreateDirectory(directory);

		var connections = new SqliteConnectionFactory(
			$"Data Source={Path.Combine(directory, "auth.db")}"
		);
		await using (var connection = await connections.OpenAsync(CancellationToken.None))
		{
			await using var wal = connection.CreateCommand();
			wal.CommandText = "PRAGMA journal_mode=WAL;";
			await wal.ExecuteNonQueryAsync();
			await SqlSchemaMigrator.ApplyAsync(connection, AuthSchema.Migrations);
		}

		var fixture = new AuthenticationFixture(directory, connections);
		await fixture.SeedAsync();
		return fixture;
	}

	public async Task<DateTimeOffset> SessionExpiryAsync() =>
		(await Sessions.FindByTokenHashAsync(CredentialToken.Hash(SessionToken)))!.ExpiresAt;

	public async Task<DateTimeOffset?> ApiKeyLastUsedAsync() =>
		(await ApiClients.FindBySecretHashAsync(CredentialToken.Hash(ApiKey)))!.LastUsedAt;

	private async Task SeedAsync()
	{
		var now = Time.GetUtcNow();
		var user = User.Guest("bench@stocash.test", now);
		await Users.AddAsync(user);

		// A ceiling far past anything a run reaches: the slide benchmark moves
		// the clock forward on every call, and a session that hit its absolute
		// limit would stop writing and quietly turn into the read-only case.
		var session = UserSession.Issue(
			user.Id,
			now,
			new AuthOptions().SessionIdleLifetime,
			TimeSpan.FromDays(36500)
		);
		await Sessions.AddAsync(session.Session);
		SessionToken = session.Token;

		var key = ApiClient.Issue(user.Id, "bench", null, now);
		await ApiClients.AddAsync(key.Client);
		ApiKey = key.Secret;

		// A key that has never been used writes on its first request. Spend
		// that now, so the read-only benchmark starts in its steady state.
		await Authenticator.AuthenticateAsync(ApiKey);
	}

	public void Dispose()
	{
		// Pooled connections hold the file open, and the directory cannot go
		// while they do.
		SqliteConnection.ClearAllPools();
		Directory.Delete(_directory, recursive: true);
	}
}
