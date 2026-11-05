using StoCash.Domain.Payouts;

namespace StoCash.Api.Contracts;

/// <summary>The owner's view of one of their payout accounts.</summary>
/// <param name="NotificationSourceId">
/// The bank sender whose mail reports on this account, or null when nothing
/// watches it. Accounts at the same bank on the same mailbox share it.
/// </param>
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
	Guid? NotificationSourceId,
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
			account.NotificationSourceId,
			account.CreatedAt
		);
}
