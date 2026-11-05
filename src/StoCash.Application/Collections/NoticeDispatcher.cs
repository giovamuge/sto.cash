using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Domain.Identity;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Collections;

/// <summary>
/// Sends what <see cref="CollectionPolicy"/> says is owed, and records it.
///
/// What it reads is <see cref="ChasedPayments"/>: only payments that can still
/// cause an email, so the work per run follows what is being chased.
/// </summary>
public sealed class NoticeDispatcher(
	StoCashDbContext dbContext,
	UserStore users,
	NoticeComposer composer,
	IEmailSender sender,
	TimeProvider timeProvider,
	ILogger<NoticeDispatcher> logger
)
{
	public async Task<(int Sent, int Failed)> DispatchAsync(
		DateOnly today,
		CollectionRules rules,
		int budget,
		CancellationToken cancellationToken
	)
	{
		var now = timeProvider.GetUtcNow();
		var payments = await ChasedPayments.LoadAsync(dbContext, now, cancellationToken);
		var ids = payments.Select(payment => payment.Id).ToList();
		var history = (
			await dbContext
				.PaymentNotices.AsNoTracking()
				.Where(notice => ids.Contains(notice.PaymentId))
				.ToListAsync(cancellationToken)
		).ToLookup(notice => notice.PaymentId);

		var owners = new Dictionary<Guid, User?>();
		int sent = 0,
			failed = 0;

		// What was sent is recorded once, at the end — also when the run is
		// stopped or breaks halfway, so a notice that went out is never sent
		// again. The notices are the only thing this run writes (the payments
		// are read untracked), so one save is one insert per notice and no
		// more; a save per notice would be a write transaction each, for the
		// sake of a process killed between two of them.
		try
		{
			foreach (var payment in payments)
			{
				if (sent + failed >= budget)
				{
					break;
				}

				// A payment can owe two notices at once — the owner's and the
				// payer's receipt — so each is re-asked after recording the last.
				var notices = history[payment.Id].ToList();
				while (sent + failed < budget)
				{
					var kind = CollectionPolicy.Next(payment, notices, today, rules);
					if (kind is null)
					{
						break;
					}

					if (!await TrySendAsync(kind.Value, payment, owners, cancellationToken))
					{
						failed++;
						break;
					}

					var notice = PaymentNotice.Record(payment.Id, kind.Value, now);
					dbContext.PaymentNotices.Add(notice);
					notices.Add(notice);
					sent++;
				}
			}
		}
		finally
		{
			// Not cancellable: skipping it would send what already went out again.
			await dbContext.SaveChangesAsync(CancellationToken.None);
		}

		return (sent, failed);
	}

	/// <summary>
	/// False when the sender refused. Nobody to send to — an owner deleted
	/// since — counts as sent, so the payment does not stay chased for ever.
	/// </summary>
	private async Task<bool> TrySendAsync(
		NoticeKind kind,
		Payment payment,
		Dictionary<Guid, User?> owners,
		CancellationToken cancellationToken
	)
	{
		if (!owners.TryGetValue(payment.OwnerUserId, out var owner))
		{
			owner = await users.FindByIdAsync(payment.OwnerUserId, cancellationToken);
			owners[payment.OwnerUserId] = owner;
		}

		var message = owner is null ? null : composer.Compose(kind, payment, owner);
		if (message is null)
		{
			return true;
		}

		try
		{
			await sender.SendAsync(message, cancellationToken);
			return true;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// Not recorded, so the policy picks it again next run.
			logger.LogWarning(ex, "{Kind} for payment {PaymentId} was not sent", kind, payment.Id);
			return false;
		}
	}
}
