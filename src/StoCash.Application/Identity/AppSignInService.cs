using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// The two ends of handing an external sign-in back to the phone app: a
/// one-time code issued when the provider's callback completes, and the
/// exchange where the app proves it started the flow and collects a session.
/// </summary>
public sealed class AppSignInService(
	AppSignInHandoffStore handoffs,
	UserStore users,
	ExternalSignInService signIn,
	TimeProvider timeProvider
)
{
	/// <summary>Long enough for the browser to hand the link to the app, no more.</summary>
	public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);

	public async Task<string> IssueAsync(
		Guid userId,
		string challenge,
		CancellationToken cancellationToken = default
	)
	{
		var issued = AppSignInHandoff.Issue(userId, challenge, timeProvider.GetUtcNow(), Lifetime);
		await handoffs.AddAsync(issued.Handoff, cancellationToken);
		return issued.Code;
	}

	/// <summary>
	/// A session for the code, when the verifier is the one its challenge was
	/// made from. A wrong verifier does not spend the code — whoever intercepted
	/// it cannot burn the app's sign-in — and every refusal reads the same.
	/// </summary>
	public async Task<ExternalSignInOutcome> ExchangeAsync(
		string? code,
		string? verifier,
		CancellationToken cancellationToken = default
	)
	{
		var refused = ExternalSignInOutcome.Failed(ExternalSignInResult.InvalidState);
		if (
			!AppSignInHandoff.IsWellFormed(verifier)
			|| !CredentialToken.TryHash(code, out var codeHash)
		)
		{
			return refused;
		}

		var handoff = await handoffs.FindByCodeHashAsync(codeHash, cancellationToken);
		if (
			handoff is null
			|| !handoff.IsProvenBy(verifier!)
			|| !handoff.TryConsume(timeProvider.GetUtcNow())
			|| !await handoffs.ConsumeAsync(handoff, cancellationToken)
		)
		{
			return refused;
		}

		var user = await users.FindByIdAsync(handoff.UserId, cancellationToken);
		if (user is null)
		{
			return refused;
		}

		var token = await signIn.StartSessionAsync(user.Id, cancellationToken);
		return ExternalSignInOutcome.Success(token, user, null);
	}
}
