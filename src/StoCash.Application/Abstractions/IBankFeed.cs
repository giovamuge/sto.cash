using StoCash.Application.Banking;

namespace StoCash.Application.Abstractions;

/// <summary>
/// A bank's ledger as evidence (docs/PRODUCT.md §4): the consent the owner
/// gives at their bank, and the incoming credits of the accounts it covers.
/// Implemented in StoCash.Banking over Enable Banking, account information
/// only — this port has no way to move money, and must never get one.
/// Whatever goes wrong on the other side, a failure is an
/// <see cref="HttpRequestException"/>: callers have one thing to catch.
/// </summary>
public interface IBankFeed
{
	/// <summary>False when no Enable Banking application is configured: then the option is not offered.</summary>
	bool IsConfigured { get; }

	Task<IReadOnlyList<BankInstitution>> ListInstitutionsAsync(
		string country,
		CancellationToken cancellationToken = default
	);

	/// <returns>The bank's consent screen, for the owner's browser.</returns>
	Task<string> StartConsentAsync(
		BankInstitution institution,
		DateTimeOffset validUntil,
		string redirectUrl,
		string state,
		CancellationToken cancellationToken = default
	);

	/// <summary>Null when the bank refuses the code (used, expired, or the owner cancelled).</summary>
	Task<BankSession?> OpenSessionAsync(string code, CancellationToken cancellationToken = default);

	/// <summary>
	/// Booked incoming credits from <paramref name="from"/> on. Debits, pending
	/// entries and anything unreadable are left out here, so they never reach
	/// StoCash's storage or reconciliation.
	/// </summary>
	Task<BankRead> ReadCreditsAsync(
		string accountUid,
		DateOnly from,
		CancellationToken cancellationToken = default
	);

	/// <summary>Best effort: a session already ended is not an error.</summary>
	Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default);
}
