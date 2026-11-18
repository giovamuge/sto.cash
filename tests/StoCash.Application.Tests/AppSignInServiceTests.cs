using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// Handing an external sign-in to the phone app. The code travels in a link
/// another app could read, so it must be worthless without the verifier, and
/// good once, briefly.
/// </summary>
public sealed class AppSignInServiceTests : IAsyncLifetime
{
	private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

	private readonly FakeTimeProvider _time = new(Now);
	private SqliteAuthTestDatabase _database = null!;
	private AppSignInService _sut = null!;
	private Guid _userId;

	public async Task InitializeAsync()
	{
		_database = await SqliteAuthTestDatabase.CreateAsync();
		var users = new UserStore(_database.Connections);
		var signIn = new ExternalSignInService(
			users,
			new ExternalLoginStore(_database.Connections),
			new UserSessionStore(_database.Connections),
			_time,
			Options.Create(
				new AuthOptions
				{
					SessionIdleLifetime = TimeSpan.FromDays(7),
					SessionAbsoluteLifetime = TimeSpan.FromDays(30),
				}
			)
		);
		_sut = new AppSignInService(
			new AppSignInHandoffStore(_database.Connections),
			users,
			signIn,
			_time
		);

		var (_, user) = await signIn.AuthenticateAsync(
			new ExternalIdentity(AuthProvider.Apple, "001.abc", "anna@example.com", true, null)
		);
		_userId = user!.Id;
	}

	public async Task DisposeAsync() => await _database.DisposeAsync();

	private const string Verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";

	[Fact]
	public async Task The_verifier_behind_the_challenge_collects_a_session_once()
	{
		var code = await _sut.IssueAsync(_userId, Pkce.Challenge(Verifier));

		var first = await _sut.ExchangeAsync(code, Verifier);
		var replay = await _sut.ExchangeAsync(code, Verifier);

		Assert.Equal(ExternalSignInResult.Success, first.Result);
		Assert.StartsWith(CredentialToken.SessionPrefix, first.SessionToken);
		Assert.Equal(_userId, first.User!.Id);
		Assert.Equal(ExternalSignInResult.InvalidState, replay.Result);
	}

	[Fact]
	public async Task A_wrong_verifier_is_refused_without_spending_the_code()
	{
		var code = await _sut.IssueAsync(_userId, Pkce.Challenge(Verifier));

		var intercepted = await _sut.ExchangeAsync(code, new string('A', 43));
		var app = await _sut.ExchangeAsync(code, Verifier);

		Assert.Null(intercepted.SessionToken);
		Assert.Equal(ExternalSignInResult.Success, app.Result);
	}

	[Fact]
	public async Task An_expired_code_is_refused()
	{
		var code = await _sut.IssueAsync(_userId, Pkce.Challenge(Verifier));
		_time.Advance(AppSignInService.Lifetime);

		Assert.Equal(
			ExternalSignInResult.InvalidState,
			(await _sut.ExchangeAsync(code, Verifier)).Result
		);
	}

	[Theory]
	[InlineData(null, Verifier)]
	[InlineData("ah_NOTAREALCODEAAAAAAAAAAAAA", Verifier)]
	[InlineData("ah_NOTAREALCODEAAAAAAAAAAAAA", "short")]
	[InlineData(
		"ah_NOTAREALCODEAAAAAAAAAAAAA",
		"dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk-and-much-longer"
	)]
	public async Task Malformed_or_unknown_input_is_refused(string? code, string verifier)
	{
		Assert.Equal(
			ExternalSignInResult.InvalidState,
			(await _sut.ExchangeAsync(code, verifier)).Result
		);
	}
}
