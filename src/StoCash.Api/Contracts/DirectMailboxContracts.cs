using StoCash.Domain.Mailboxes;

namespace StoCash.Api.Contracts;

/// <param name="ReturnUrl">Site-relative page to land on afterwards; anything else is ignored.</param>
/// <param name="LoginHint">The Gmail address, so Google preselects that account.</param>
public sealed record GmailAuthorizeRequest(string? ReturnUrl = null, string? LoginHint = null);

/// <param name="Url">Google's consent page. The client sends the browser there.</param>
public sealed record GmailAuthorizeResponse(string Url);

/// <param name="Status">connected · scope_not_granted · rejected · plan_limit · invalid_state</param>
public sealed record GmailCallbackResponse(string Status, string? ReturnUrl, Guid? MailboxId);

/// <param name="AccountEmail">The Google account that granted read access.</param>
/// <param name="Paused">Access was revoked or refused repeatedly; reconnect to resume.</param>
public sealed record DirectMailboxStatusResponse(
	string AccountEmail,
	DateTimeOffset? LastPolledAt,
	string? LastError,
	bool Paused
)
{
	public static DirectMailboxStatusResponse FromDomain(MailboxCredential credential) =>
		new(
			credential.AccountEmail,
			credential.LastPolledAt,
			credential.LastError,
			!credential.IsActive
		);
}
