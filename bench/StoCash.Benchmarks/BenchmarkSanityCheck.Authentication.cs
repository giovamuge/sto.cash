namespace StoCash.Benchmarks;

/// <summary>
/// The four authentication benchmarks differ only in whether the conditional
/// UPDATE fires, so each is checked against the stored row: an "UPDATE"
/// benchmark must move the row it claims to write, and a read-only one must
/// leave it alone.
///
/// A session and a key each get a fixture of their own. BenchmarkDotNet runs
/// every benchmark in its own process; here they share one, and the "slides"
/// case moves the clock past the resolution, which would make the next
/// read-only case write.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	private static async Task<int> CheckAuthenticationAsync() =>
		await CheckSessionAsync() + await CheckApiKeyAsync();

	private static async Task<int> CheckSessionAsync()
	{
		var failures = 0;
		var benchmarks = new AuthenticationBenchmarks();
		await benchmarks.Setup();

		try
		{
			var fixture = benchmarks.Fixture;

			var before = await fixture.SessionExpiryAsync();
			var principal = await benchmarks.Session();
			var after = await fixture.SessionExpiryAsync();
			failures += Report(
				principal is not null && after == before,
				"session token authenticates without writing",
				$"{Verdict(principal)}, row unchanged: {after == before}"
			);

			principal = await benchmarks.SessionSlides();
			var slid = await fixture.SessionExpiryAsync();
			failures += Report(
				principal is not null && slid > after,
				"session token, deadline slides, writes",
				$"{Verdict(principal)}, expiry moved: {slid > after}"
			);
		}
		finally
		{
			benchmarks.Cleanup();
		}

		return failures;
	}

	private static async Task<int> CheckApiKeyAsync()
	{
		var failures = 0;
		var benchmarks = new AuthenticationBenchmarks();
		await benchmarks.Setup();

		try
		{
			var fixture = benchmarks.Fixture;

			var before = await fixture.ApiKeyLastUsedAsync();
			var principal = await benchmarks.ApiKey();
			var after = await fixture.ApiKeyLastUsedAsync();
			failures += Report(
				principal is not null && before is not null && after == before,
				"API key authenticates without writing",
				$"{Verdict(principal)}, row unchanged: {after == before}"
			);

			principal = await benchmarks.ApiKeyTouches();
			var touched = await fixture.ApiKeyLastUsedAsync();
			failures += Report(
				principal is not null && touched > after,
				"API key, last use recorded, writes",
				$"{Verdict(principal)}, last use moved: {touched > after}"
			);
		}
		finally
		{
			benchmarks.Cleanup();
		}

		return failures;
	}

	private static string Verdict(object? principal) => principal is null ? "rejected" : "accepted";
}
