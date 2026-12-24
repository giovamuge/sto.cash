namespace StoCash.Application.Banking;

/// <summary>A bank the owner can connect, as Enable Banking lists it.</summary>
/// <param name="MaxConsentDays">How long this bank lets a consent last; null when it does not say.</param>
public sealed record BankInstitution(string Name, string Country, int? MaxConsentDays);

/// <summary>An opened consent: the session that reads, and the accounts it covers.</summary>
public sealed record BankSession(
	string SessionId,
	BankInstitution Institution,
	DateTimeOffset ValidUntil,
	IReadOnlyList<BankAccount> Accounts
);

public sealed record BankAccount(string Uid, string? Iban, string? Name, string Currency);

/// <summary>
/// One booked incoming credit, reduced to what reconciliation reads — the
/// same signals an email notification carries.
/// </summary>
/// <param name="TransactionId">The bank's own id for the entry, when it gives one.</param>
public sealed record BankCredit(
	DateOnly BookingDate,
	decimal Amount,
	string Currency,
	string? Debtor,
	string? DebtorIban,
	string? Reference,
	string? TransactionId
);

/// <summary>What a read returned: the credits, or that the consent is gone.</summary>
public sealed record BankRead(IReadOnlyList<BankCredit> Credits, bool ConsentEnded)
{
	public static BankRead Ended { get; } = new([], true);
}
