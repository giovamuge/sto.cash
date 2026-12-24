using System.Net;

namespace StoCash.Mobile.Client;

/// <summary>The API answered and refused.</summary>
public sealed class ApiException(HttpStatusCode status, string? code = null, string? detail = null)
	: Exception($"StoCash API returned {(int)status}.")
{
	public HttpStatusCode Status { get; } = status;

	/// <summary>
	/// The problem's stable machine-readable <c>code</c> (snake_case, never
	/// reworded) — <c>{"code": "slug_taken", ...}</c> reads here as
	/// "slug_taken". Screens pick their message from it rather than from the
	/// status code, which several reasons share.
	/// </summary>
	public string? Code { get; } = code;

	/// <summary>The problem's human text. Shown at most, never matched on.</summary>
	public string? Detail { get; } = detail;

	public bool IsUnauthorized => Status == HttpStatusCode.Unauthorized;

	/// <summary>An address already registered, which the sign-up form reports as such.</summary>
	public bool IsConflict => Status == HttpStatusCode.Conflict;

	public bool IsNotFound => Status == HttpStatusCode.NotFound;

	/// <summary>
	/// Creating requests and accounts takes a verified address; the screen
	/// says so instead of a generic error.
	/// </summary>
	public bool IsEmailNotVerified =>
		Status == HttpStatusCode.Forbidden && Code == "email_not_verified";

	/// <summary>The account's plan does not include this; the screen points at Settings › Plan.</summary>
	public bool IsPlanLimit => Status == HttpStatusCode.Forbidden && Code == "plan_limit";
}

/// <summary>
/// The API could not be reached at all. Separate from <see cref="ApiException"/>
/// because it says nothing about the request and everything about the network
/// the phone is on — the screen should offer to retry, not to sign in again.
/// </summary>
public sealed class ApiUnavailableException(string path, Exception cause)
	: Exception($"StoCash API unreachable at {path}.", cause);
