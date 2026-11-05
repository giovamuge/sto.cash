using StoCash.Domain.Payments;

namespace StoCash.Application.Summary;

/// <summary>
/// The counts a client shows beside its navigation, and the amounts on its
/// home. Every status is present, zero when the owner has none, so a client
/// never has to tell "none" from "not reported".
/// </summary>
/// <param name="ToCollect">Pending requests, summed per currency.</param>
/// <param name="Collected">Requests paid since <paramref name="CollectedSince"/>, summed per currency.</param>
public sealed record OwnerSummary(
	IReadOnlyDictionary<PaymentStatus, int> PaymentsByStatus,
	int PayoutAccounts,
	int ConnectedMailboxes,
	IReadOnlyList<CurrencyTotal> ToCollect,
	IReadOnlyList<CurrencyTotal> Collected,
	DateTimeOffset CollectedSince
)
{
	public int Payments => PaymentsByStatus.Values.Sum();

	/// <summary>Payments waiting for the owner to confirm or dismiss them.</summary>
	public int NeedingReview => PaymentsByStatus[PaymentStatus.NeedsReview];
}

/// <summary>An amount in one currency, with how many requests make it up. Currencies are never added together.</summary>
public sealed record CurrencyTotal(string Currency, decimal Amount, int Count);
