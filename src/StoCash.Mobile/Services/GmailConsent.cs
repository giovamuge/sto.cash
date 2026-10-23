namespace StoCash.Mobile.Services;

/// <summary>
/// Google's consent screen for read-only Gmail access, shown in the system's
/// authentication session (ASWebAuthenticationSession on iOS, a Custom Tab on
/// Android) rather than an embedded web view, which Google refuses for OAuth.
///
/// The console's callback route hands the outcome back as a
/// <c>stocash://gmail</c> link when the flow was started with
/// <see cref="ReturnPath"/>, and the session closes itself on it.
/// </summary>
internal sealed class GmailConsent
{
	/// <summary>The return path that tells the console to hand back to the app.</summary>
	public const string ReturnPath = "/mailboxes/app";

	private static readonly Uri Callback = new("stocash://gmail");

	public async Task<GmailConsentResult> RequestAsync(Uri consentUrl)
	{
		try
		{
			var result = await WebAuthenticator.Default.AuthenticateAsync(
				new WebAuthenticatorOptions { Url = consentUrl, CallbackUrl = Callback }
			);

			if (
				result.Properties.TryGetValue("mailbox", out var id)
				&& Guid.TryParse(id, out var mailboxId)
			)
			{
				return new GmailConsentResult(mailboxId, null);
			}

			return new GmailConsentResult(
				null,
				result.Properties.TryGetValue("gmail", out var status) ? status : "rejected"
			);
		}
		catch (TaskCanceledException)
		{
			// The owner closed the sheet: nothing to say about it.
			return new GmailConsentResult(null, null);
		}
	}
}

/// <param name="Error">
/// The console's outcome when Google did not grant access — declined,
/// scope_not_granted, … — or null when the owner simply closed the sheet.
/// </param>
internal readonly record struct GmailConsentResult(Guid? MailboxId, string? Error);
