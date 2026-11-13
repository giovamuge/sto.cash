namespace StoCash.Mobile.Services;

/// <summary>
/// The web addresses a payer opens — /pay/{token} and /{slug} — on the public
/// origin of the console, not the API's. Configured beside the API address in
/// MauiProgram, so a link sent from the phone is the same link the console
/// would have sent.
/// </summary>
internal sealed class PublicLinks(string origin)
{
	private readonly string _origin = origin.TrimEnd('/');

	public string Origin => _origin;

	public string Payment(string token) => $"{_origin}/pay/{Uri.EscapeDataString(token)}";

	/// <summary>Where a forgotten password is reset: the console's page, in the browser.</summary>
	public string ForgotPassword => $"{_origin}/forgot-password";

	public string Profile(string slug) => $"{_origin}/{Uri.EscapeDataString(slug)}";
}
