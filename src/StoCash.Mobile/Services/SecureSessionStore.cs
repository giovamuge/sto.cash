using StoCash.Mobile.Client;

namespace StoCash.Mobile.Services;

/// <summary>
/// The bearer token in the platform keychain — Keychain on iOS, EncryptedSharedPreferences
/// on Android — rather than in preferences. It is a credential, and the phone
/// already has somewhere designed to keep one.
/// </summary>
internal sealed class SecureSessionStore : ISessionStore
{
	private const string Key = "stocash.session";

	public async ValueTask<string?> ReadTokenAsync()
	{
		try
		{
			return await SecureStorage.Default.GetAsync(Key);
		}
		catch (Exception)
		{
			// A keychain entry written by an older install can fail to decrypt.
			// Treat it as "no session" rather than as a crash on launch.
			return null;
		}
	}

	// Returned, not awaited: nothing happens after it. The read below keeps
	// its await because eliding it would move the failure outside the catch.
	public ValueTask WriteTokenAsync(string token) =>
		new(SecureStorage.Default.SetAsync(Key, token));

	public ValueTask ClearAsync()
	{
		SecureStorage.Default.Remove(Key);
		return ValueTask.CompletedTask;
	}
}
