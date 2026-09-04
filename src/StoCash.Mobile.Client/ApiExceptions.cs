using System.Net;

namespace StoCash.Mobile.Client;

/// <summary>The API answered and refused.</summary>
public sealed class ApiException(HttpStatusCode status)
	: Exception($"StoCash API returned {(int)status}.")
{
	public HttpStatusCode Status { get; } = status;

	public bool IsUnauthorized => Status == HttpStatusCode.Unauthorized;

	/// <summary>An address already registered, which the sign-up form reports as such.</summary>
	public bool IsConflict => Status == HttpStatusCode.Conflict;
}

/// <summary>
/// The API could not be reached at all. Separate from <see cref="ApiException"/>
/// because it says nothing about the request and everything about the network
/// the phone is on — the screen should offer to retry, not to sign in again.
/// </summary>
public sealed class ApiUnavailableException(string path, Exception cause)
	: Exception($"StoCash API unreachable at {path}.", cause);
