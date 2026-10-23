namespace StoCash.Mobile.Client;

/// <summary>
/// Where the bearer token lives. An interface because the client is a plain
/// net10.0 library that must stay testable without the MAUI workload — the
/// implementation that reaches for the platform keychain belongs to the app.
/// </summary>
public interface ISessionStore
{
	ValueTask<string?> ReadTokenAsync();

	ValueTask WriteTokenAsync(string token);

	ValueTask ClearAsync();
}
