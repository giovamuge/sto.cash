using StoCash.Application.Summary;

namespace StoCash.Api.Contracts;

/// <param name="PaymentsByStatus">Every status, keyed by name, zero where the owner has none.</param>
/// <param name="NeedingReview">The payments waiting for the owner to confirm or dismiss them.</param>
/// <param name="ToCollect">Pending requests, summed per currency, the currency with most requests first.</param>
/// <param name="Collected">Requests paid since <paramref name="CollectedSince"/>, summed per currency.</param>
public sealed record OwnerSummaryResponse(
	int Payments,
	IReadOnlyDictionary<string, int> PaymentsByStatus,
	int NeedingReview,
	int PayoutAccounts,
	int ConnectedMailboxes,
	IReadOnlyList<CurrencyTotalResponse> ToCollect,
	IReadOnlyList<CurrencyTotalResponse> Collected,
	DateTimeOffset CollectedSince
)
{
	public static OwnerSummaryResponse FromDomain(OwnerSummary summary) =>
		new(
			summary.Payments,
			summary.PaymentsByStatus.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
			summary.NeedingReview,
			summary.PayoutAccounts,
			summary.ConnectedMailboxes,
			[.. summary.ToCollect.Select(CurrencyTotalResponse.FromDomain)],
			[.. summary.Collected.Select(CurrencyTotalResponse.FromDomain)],
			summary.CollectedSince
		);
}

/// <summary>An amount in one currency and how many requests make it up.</summary>
public sealed record CurrencyTotalResponse(string Currency, decimal Amount, int Count)
{
	public static CurrencyTotalResponse FromDomain(CurrencyTotal total) =>
		new(total.Currency, total.Amount, total.Count);
}
