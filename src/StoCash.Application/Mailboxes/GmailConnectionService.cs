using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Application.Identity;
using StoCash.Application.Security;
using StoCash.Domain.Identity;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Connecting a Gmail inbox directly, with the owner's consent on Google's own
/// screen — the opt-in alternative to forwarding. StoCash never sees a
/// password: it holds a read-only grant (<c>gmail.readonly</c>) that the owner
/// can revoke from their Google account at any time.
///
/// The flow reuses sign-in's single-use state and PKCE pair, marked with its
/// purpose and the account that asked, because the callback arrives without a
/// credential of its own.
/// </summary>
public sealed partial class GmailConnectionService(
	StoCashDbContext dbContext,
	ConnectedMailboxService mailboxes,
	OAuthAuthorizationStateStore states,
	IGmailAuthorization google,
	SecretProtector protector,
	TimeProvider timeProvider,
	IOptions<OAuthOptions> options
)
{
	public bool IsAvailable => google.IsConfigured && protector.IsConfigured;

	/// <summary>
	/// Must match the URI registered with Google byte for byte, so it is built
	/// from configuration: the console's origin, which receives the browser.
	/// </summary>
	public string RedirectUri =>
		$"{options.Value.RedirectBaseUrl.TrimEnd('/')}/mailboxes/google/callback";

	/// <returns>Google's consent URL, or null when this deployment cannot hold a grant.</returns>
	public async Task<string?> StartAsync(
		Guid ownerUserId,
		string? returnUrl,
		string? loginHint,
		CancellationToken cancellationToken = default
	)
	{
		if (!IsAvailable)
		{
			return null;
		}

		var issued = OAuthAuthorizationState.IssueForMailbox(
			AuthProvider.Google,
			ownerUserId,
			OAuthFlowService.SafeReturnUrl(returnUrl),
			timeProvider.GetUtcNow(),
			options.Value.AuthorizationLifetime
		);
		await states.AddAsync(issued.State, cancellationToken);

		return google.BuildAuthorizationUrl(
			issued.StateToken,
			issued.CodeChallenge,
			RedirectUri,
			string.IsNullOrWhiteSpace(loginHint) ? null : loginHint.Trim()
		);
	}

	public async Task<GmailConnectOutcome> CompleteAsync(
		string code,
		string state,
		CancellationToken cancellationToken = default
	)
	{
		if (!IsAvailable)
		{
			return new GmailConnectOutcome(GmailConnectStatus.NotConfigured);
		}

		var now = timeProvider.GetUtcNow();
		var pending = await states.RedeemAsync(
			state,
			AuthProvider.Google,
			OAuthPurpose.MailboxAccess,
			now,
			cancellationToken
		);
		if (pending?.UserId is not { } owner)
		{
			return new GmailConnectOutcome(GmailConnectStatus.InvalidState);
		}

		var grant = await google.ExchangeCodeAsync(
			code,
			pending.CodeVerifier,
			RedirectUri,
			cancellationToken
		);
		if (grant is null)
		{
			return new GmailConnectOutcome(GmailConnectStatus.Rejected, pending.ReturnUrl);
		}

		if (!grant.ReadOnlyGranted)
		{
			// Holding a token that cannot read mail is useless; hand it back.
			await google.RevokeAsync(grant.RefreshToken, cancellationToken);
			return new GmailConnectOutcome(GmailConnectStatus.ScopeNotGranted, pending.ReturnUrl);
		}

		if (!await mailboxes.CanConnectAsync(owner, grant.AccountEmail, cancellationToken))
		{
			await google.RevokeAsync(grant.RefreshToken, cancellationToken);
			return new GmailConnectOutcome(GmailConnectStatus.PlanLimit, pending.ReturnUrl);
		}

		var mailbox = await ConnectAsync(owner, grant, now, cancellationToken);
		return new GmailConnectOutcome(GmailConnectStatus.Connected, pending.ReturnUrl, mailbox.Id);
	}
}
