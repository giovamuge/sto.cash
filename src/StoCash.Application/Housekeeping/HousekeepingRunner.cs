using Microsoft.Extensions.Logging;
using StoCash.Application.Banking;
using StoCash.Application.Payments;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Housekeeping;

/// <summary>
/// The things that would otherwise grow for ever, tidied once per run: requests
/// nobody paid in time are marked Expired, and the sessions, sign-in attempts
/// verification links and reset links that ran out are removed.
///
/// Like every recurring job it does its work once and returns; when it runs
/// is the operating system's business (the worker's timer), never this
/// class's. Each step is one statement, so a run costs what there is to do
/// and not the size of the tables, and a step that has nothing to do is cheap.
/// </summary>
public sealed class HousekeepingRunner(
	PaymentService payments,
	UserSessionStore sessions,
	OAuthAuthorizationStateStore signInAttempts,
	AppSignInHandoffStore appHandoffs,
	BankConnectionService banks,
	EmailVerificationTokenStore verifications,
	PasswordResetTokenStore resets,
	TimeProvider timeProvider,
	ILogger<HousekeepingRunner> logger
)
{
	public async Task<HousekeepingOutcome> RunOnceAsync(
		CancellationToken cancellationToken = default
	)
	{
		var now = timeProvider.GetUtcNow();

		var outcome = new HousekeepingOutcome(
			await payments.ExpireOverdueAsync(cancellationToken),
			await sessions.DeleteExpiredAsync(now, cancellationToken),
			// A handoff is the tail of an external sign-in, and a bank consent
			// one more trip to someone else's screen: counted with them.
			await signInAttempts.DeleteExpiredAsync(now, cancellationToken)
				+ await appHandoffs.DeleteExpiredAsync(now, cancellationToken)
				+ await banks.DeleteExpiredAuthorizationsAsync(now, cancellationToken),
			await verifications.DeleteExpiredAsync(now, cancellationToken),
			await resets.DeleteExpiredAsync(now, cancellationToken)
		);

		logger.LogInformation(
			"Housekeeping: {Expired} request(s) marked expired; removed {Sessions} session(s), "
				+ "{Attempts} sign-in attempt(s), {Links} verification link(s), "
				+ "{Resets} reset link(s)",
			outcome.PaymentsExpired,
			outcome.SessionsRemoved,
			outcome.SignInAttemptsRemoved,
			outcome.VerificationLinksRemoved,
			outcome.ResetLinksRemoved
		);

		return outcome;
	}
}
