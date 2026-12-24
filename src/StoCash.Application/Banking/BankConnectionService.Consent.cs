using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Banking;
using StoCash.Domain.Identity;

namespace StoCash.Application.Banking;

/// <summary>The bank sending the owner back with a consent.</summary>
public sealed partial class BankConnectionService
{
	public async Task<BankConnectOutcome> CompleteAsync(
		string code,
		string state,
		CancellationToken cancellationToken = default
	)
	{
		if (!IsAvailable)
		{
			return new BankConnectOutcome(BankConnectStatus.NotConfigured);
		}

		var now = timeProvider.GetUtcNow();
		if (!CredentialToken.TryHash(state, out var hash))
		{
			return new BankConnectOutcome(BankConnectStatus.InvalidState);
		}

		var authorization = await dbContext.BankAuthorizations.SingleOrDefaultAsync(
			candidate => candidate.StateHash == hash,
			cancellationToken
		);
		if (authorization is null || !authorization.TryConsume(now))
		{
			return new BankConnectOutcome(BankConnectStatus.InvalidState);
		}

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateConcurrencyException)
		{
			// Another callback redeemed it first.
			return new BankConnectOutcome(BankConnectStatus.InvalidState);
		}

		var session = await feed.OpenSessionAsync(code, cancellationToken);
		if (session is null || session.Accounts.Count == 0)
		{
			if (session is not null)
			{
				await feed.CloseSessionAsync(session.SessionId, cancellationToken);
			}

			return new BankConnectOutcome(BankConnectStatus.Rejected, authorization.ReturnUrl);
		}

		await ConnectAsync(authorization.OwnerUserId, session, now, cancellationToken);
		return new BankConnectOutcome(
			BankConnectStatus.Connected,
			authorization.ReturnUrl,
			session.Accounts.Count
		);
	}

	/// <summary>
	/// One row per account. An account already connected under an older
	/// consent is replaced, so renewing a consent never reads an account twice.
	/// </summary>
	private async Task ConnectAsync(
		Guid owner,
		BankSession session,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		var uids = session.Accounts.Select(account => account.Uid).ToList();
		var ibans = session.Accounts.Select(account => account.Iban).OfType<string>().ToList();
		var replaced = await dbContext
			.BankConnections.Where(connection =>
				connection.OwnerUserId == owner
				&& connection.DisconnectedAt == null
				&& (
					uids.Contains(connection.AccountUid)
					|| (connection.Iban != null && ibans.Contains(connection.Iban))
				)
			)
			.ToListAsync(cancellationToken);
		foreach (var old in replaced)
		{
			old.Disconnect(now, BankDisconnectReason.Owner);
		}

		var consentId = Guid.NewGuid();
		foreach (var account in session.Accounts)
		{
			dbContext.BankConnections.Add(
				BankConnection.Connect(
					owner,
					consentId,
					session.Institution.Name,
					session.Institution.Country,
					account.Uid,
					account.Iban,
					account.Name,
					account.Currency,
					protector.Protect(session.SessionId),
					now,
					session.ValidUntil
				)
			);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
	}
}
