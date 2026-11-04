using System.Net;

namespace StoCash.Mobile.Client;

/// <summary>The API answered and refused.</summary>
public sealed class ApiException(HttpStatusCode status, string? error = null)
	: Exception($"StoCash API returned {(int)status}.")
{
	public HttpStatusCode Status { get; } = status;

	/// <summary>
	/// The API's own reason, when it gives one — <c>{"error": "slug_taken"}</c>
	/// reads here as "slug_taken". Screens pick their message from it rather
	/// than from the status code, which several reasons share.
	/// </summary>
	public string? Error { get; } = error;

	public bool IsUnauthorized => Status == HttpStatusCode.Unauthorized;

	/// <summary>An address already registered, which the sign-up form reports as such.</summary>
	public bool IsConflict => Status == HttpStatusCode.Conflict;

	public bool IsNotFound => Status == HttpStatusCode.NotFound;

	/// <summary>
	/// Creating requests and accounts takes a verified address; the screen
	/// says so instead of a generic error.
	/// </summary>
	public bool IsEmailNotVerified =>
		Status == HttpStatusCode.Forbidden
		&& Error == "https://sto.cash/problems/email-not-verified";
}

/// <summary>
/// The API could not be reached at all. Separate from <see cref="ApiException"/>
/// because it says nothing about the request and everything about the network
/// the phone is on — the screen should offer to retry, not to sign in again.
/// </summary>
public sealed class ApiUnavailableException(string path, Exception cause)
	: Exception($"StoCash API unreachable at {path}.", cause);
