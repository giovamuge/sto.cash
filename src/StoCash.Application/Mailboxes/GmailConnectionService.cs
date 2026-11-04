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
public sealed class GmailConnectionService(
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

		if (!CredentialToken.TryHash(state, out var stateHash))
		{
			return new GmailConnectOutcome(GmailConnectStatus.InvalidState);
		}

		var pending = await states.FindByStateHashAsync(stateHash, cancellationToken);
		var now = timeProvider.GetUtcNow();
		if (
			pending is not { Purpose: OAuthPurpose.MailboxAccess, UserId: { } owner }
			|| pending.Provider != AuthProvider.Google
			|| !pending.TryConsume(now)
		)
		{
			return new GmailConnectOutcome(GmailConnectStatus.InvalidState);
		}

		// Spent before the exchange, so a slow or failing Google cannot leave
		// the state open to a second attempt; of two callbacks at once only
		// the first gets to exchange.
		if (!await states.ConsumeAsync(pending, cancellationToken))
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

		var mailbox = await ConnectAsync(owner, grant, now, cancellationToken);
		return new GmailConnectOutcome(GmailConnectStatus.Connected, pending.ReturnUrl, mailbox.Id);
	}

	/// <summary>Revokes the grant at Google and deletes it. False when the mailbox is not the caller's.</summary>
	public async Task<bool> DisconnectAsync(
		Guid ownerUserId,
		Guid mailboxId,
		CancellationToken cancellationToken = default
	)
	{
		var mailbox = await mailboxes.GetAsync(ownerUserId, mailboxId, cancellationToken);
		if (mailbox is null)
		{
			return false;
		}

		var credential = await dbContext.MailboxCredentials.SingleOrDefaultAsync(
			entry => entry.MailboxId == mailboxId,
			cancellationToken
		);
		if (credential is not null)
		{
			if (protector.IsConfigured)
			{
				await google.RevokeAsync(
					protector.Unprotect(credential.ProtectedRefreshToken),
					cancellationToken
				);
			}
			dbContext.MailboxCredentials.Remove(credential);
		}

		mailbox.DisconnectDirect();
		await dbContext.SaveChangesAsync(cancellationToken);
		return true;
	}

	private async Task<ConnectedMailbox> ConnectAsync(
		Guid owner,
		GmailGrant grant,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		var mailbox = await mailboxes.CreateAsync(
			owner,
			grant.AccountEmail,
			FilterFormat.Gmail,
			cancellationToken
		);
		mailbox.ConnectDirect(now);

		await dbContext
			.MailboxCredentials.Where(entry => entry.MailboxId == mailbox.Id)
			.ExecuteDeleteAsync(cancellationToken);

		dbContext.MailboxCredentials.Add(
			MailboxCredential.Create(
				mailbox.Id,
				grant.AccountEmail,
				protector.Protect(grant.RefreshToken),
				now
			)
		);
		await dbContext.SaveChangesAsync(cancellationToken);
		return mailbox;
	}
}
