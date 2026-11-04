using BenchmarkDotNet.Attributes;
using StoCash.Application.Identity;

namespace StoCash.Benchmarks;

/// <summary>
/// What every authenticated request pays before its handler runs.
///
/// A session costs two lookups (the session by token digest, then its user)
/// and, once its deadline has moved by the write resolution, an UPDATE; an API
/// key is the same shape. The read-only case is the steady state of a busy
/// client; the writing case is what the first request after the resolution
/// pays, so both are reported rather than one averaged over a guess at the
/// ratio.
///
/// The database is a file in a temp directory, since the cost is round trips.
/// </summary>
[MemoryDiagnoser]
public class AuthenticationBenchmarks
{
	private AuthenticationFixture _fixture = null!;

	internal AuthenticationFixture Fixture => _fixture;

	[GlobalSetup]
	public async Task Setup() => _fixture = await AuthenticationFixture.CreateAsync();

	[GlobalCleanup]
	public void Cleanup() => _fixture.Dispose();

	[Benchmark(Baseline = true, Description = "session token (two lookups)")]
	public Task<AuthenticatedPrincipal?> Session() =>
		_fixture.Authenticator.AuthenticateAsync(_fixture.SessionToken);

	[Benchmark(Description = "session token, deadline slides (adds an UPDATE)")]
	public Task<AuthenticatedPrincipal?> SessionSlides()
	{
		_fixture.Time.Advance(AuthenticationFixture.Step);
		return _fixture.Authenticator.AuthenticateAsync(_fixture.SessionToken);
	}

	[Benchmark(Description = "API key (two lookups)")]
	public Task<AuthenticatedPrincipal?> ApiKey() =>
		_fixture.Authenticator.AuthenticateAsync(_fixture.ApiKey);

	[Benchmark(Description = "API key, last use recorded (adds an UPDATE)")]
	public Task<AuthenticatedPrincipal?> ApiKeyTouches()
	{
		_fixture.Time.Advance(AuthenticationFixture.Step);
		return _fixture.Authenticator.AuthenticateAsync(_fixture.ApiKey);
	}
}
