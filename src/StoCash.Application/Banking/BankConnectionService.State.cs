using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Banking;
using StoCash.Domain.Identity;

namespace StoCash.Application.Banking;

/// <summary>The single-use state a consent carries: spending it, with or without a connection.</summary>
public sealed partial class BankConnectionService
{
	/// <summary>
	/// The owner said no at the bank. The state is spent, and still says where
	/// they started from: a page of the console, or the phone app.
	/// </summary>
	public async Task<BankConnectOutcome> DeclineAsync(
		string? state,
		CancellationToken cancellationToken = default
	)
	{
		var authorization = state is null
			? null
			: await RedeemAsync(state, timeProvider.GetUtcNow(), cancellationToken);
		return new BankConnectOutcome(BankConnectStatus.Declined, authorization?.ReturnUrl);
	}

	/// <returns>The consent this state was issued for, now used; null when there is none to use.</returns>
	private async Task<BankAuthorization?> RedeemAsync(
		string state,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		if (!CredentialToken.TryHash(state, out var hash))
		{
			return null;
		}

		var authorization = await dbContext.BankAuthorizations.SingleOrDefaultAsync(
			candidate => candidate.StateHash == hash,
			cancellationToken
		);
		if (authorization is null || !authorization.TryConsume(now))
		{
			return null;
		}

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			return authorization;
		}
		catch (DbUpdateConcurrencyException)
		{
			// Another callback redeemed it first.
			return null;
		}
	}
}
