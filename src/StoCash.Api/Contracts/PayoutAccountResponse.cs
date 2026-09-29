using StoCash.Domain.Payouts;

namespace StoCash.Api.Contracts;

/// <summary>The owner's view of one of their payout accounts.</summary>
public sealed record PayoutAccountResponse(
	Guid Id,
	string DisplayName,
	string? Iban,
	string? HolderName,
	string? Bic,
	string? PayPalHandle,
	string? SatispayHandle,
	string? RevolutHandle,
	bool IsDefault,
	bool SupportsSepaQr,
	DateTimeOffset CreatedAt
)
{
	public static PayoutAccountResponse FromDomain(PayoutAccount account) =>
		new(
			account.Id,
			account.DisplayName,
			account.Iban,
			account.HolderName,
			account.Bic,
			account.PayPalHandle,
			account.SatispayHandle,
			account.RevolutHandle,
			account.IsDefault,
			account.SupportsSepaQr,
			account.CreatedAt
		);
}
