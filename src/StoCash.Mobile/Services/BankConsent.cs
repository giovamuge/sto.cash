namespace StoCash.Mobile.Services;

/// <summary>
/// The bank's consent screen, in the system's authentication session like
/// Google's (<see cref="GmailConsent"/>). Started with <see cref="ReturnPath"/>,
/// the console's callback hands the outcome back as a <c>stocash://bank</c>
/// link and the session closes itself on it.
/// </summary>
internal sealed class BankConsent
{
	/// <summary>The return path that tells the console to hand back to the app.</summary>
	public const string ReturnPath = "/banks/app";

	private static readonly Uri Callback = new("stocash://bank");

	/// <returns>The console's outcome (connected, declined, …), or null when the owner closed the sheet.</returns>
	public async Task<string?> RequestAsync(Uri consentUrl)
	{
		try
		{
			var result = await WebAuthenticator.Default.AuthenticateAsync(
				new WebAuthenticatorOptions { Url = consentUrl, CallbackUrl = Callback }
			);
			return result.Properties.TryGetValue("bank", out var status) ? status : "rejected";
		}
		catch (TaskCanceledException)
		{
			return null;
		}
	}
}
