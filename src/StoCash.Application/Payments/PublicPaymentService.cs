using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payments;

public enum LinkEventResult
{
	Recorded,
	NotFound,
	Invalid,
}

public sealed record LinkEventOutcome(LinkEventResult Result, string? Problem = null);

/// <summary>
/// What a payer without an account may do with a payment token: find the
/// payment, and report what they did on its page. The write never touches the
/// payment itself — an "opened" event must not be able to look like a
/// reconciliation, so it lands in its own table.
/// </summary>
public sealed class PublicPaymentService(StoCashDbContext dbContext, TimeProvider timeProvider)
{
	public async Task<Payment?> FindByTokenAsync(
		string token,
		CancellationToken cancellationToken = default
	)
	{
		var normalized = Normalize(token);
		if (normalized.Length == 0)
		{
			return null;
		}

		// An unknown token and a token belonging to someone else are the same
		// answer, because from out here they are the same thing.
		return await dbContext
			.Payments.AsNoTracking()
			.SingleOrDefaultAsync(candidate => candidate.Token == normalized, cancellationToken);
	}

	public async Task<LinkEventOutcome> RecordEventAsync(
		string token,
		PaymentLinkEventKind kind,
		PaymentMethod? method,
		CancellationToken cancellationToken = default
	)
	{
		var payment = await FindByTokenAsync(token, cancellationToken);
		if (payment is null)
		{
			return new LinkEventOutcome(LinkEventResult.NotFound);
		}

		PaymentLinkEvent recorded;
		try
		{
			recorded = PaymentLinkEvent.Record(payment.Id, kind, timeProvider.GetUtcNow(), method);
		}
		catch (ArgumentException ex)
		{
			return new LinkEventOutcome(LinkEventResult.Invalid, ex.Message);
		}

		// Past the ceiling the event is dropped, and the answer is the same: the
		// payer cannot tell, and has no use for telling. Two requests racing at
		// the limit may both get in; the ceiling is for abuse, not for counting.
		var kept = await dbContext.PaymentLinkEvents.CountAsync(
			link => link.PaymentId == payment.Id,
			cancellationToken
		);
		if (kept < PaymentLinkEvent.MaxPerPayment)
		{
			dbContext.PaymentLinkEvents.Add(recorded);
			await dbContext.SaveChangesAsync(cancellationToken);
		}

		return new LinkEventOutcome(LinkEventResult.Recorded);
	}

	/// <summary>
	/// Tokens are stored dash-free and upper case, but they are displayed as
	/// PAY-X7K29Q4M and retyped by humans. Accepting either form here is the
	/// same normalization the email parser already applies before matching.
	/// </summary>
	private static string Normalize(string token) =>
		token.Replace("-", "", StringComparison.Ordinal).Trim().ToUpperInvariant();
}
