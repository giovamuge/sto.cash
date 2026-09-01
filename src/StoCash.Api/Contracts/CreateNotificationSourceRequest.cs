using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

/// <param name="PayoutAccountId">
/// Optional. Which payout account this sender reports on, so the owner can see
/// per account whether the mail confirming it is being watched. Nothing in
/// reconciliation reads it.
/// </param>
public sealed record CreateNotificationSourceRequest(
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string>? ContentKeywords,
	FilterFormat FilterFormat,
	string MailboxAddress,
	string? AmountLabel = null,
	string? IbanLabel = null,
	string? DebtorLabel = null,
	Guid? PayoutAccountId = null
);
