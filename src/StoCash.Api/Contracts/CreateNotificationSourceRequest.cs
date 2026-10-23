using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

/// <param name="ConnectedMailboxId">
/// Which connected mailbox this source's notifications arrive through. It must
/// belong to the caller: the mailbox's ingest address is what attributes an
/// incoming message to an account.
/// </param>
/// <param name="PayoutAccountId">
/// Optional. Which payout account this sender reports on, so the owner can see
/// per account whether the mail confirming it is being watched. Nothing in
/// reconciliation reads it.
/// </param>
public sealed record CreateNotificationSourceRequest(
	Guid ConnectedMailboxId,
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string>? ContentKeywords,
	FilterFormat FilterFormat,
	string? AmountLabel = null,
	string? IbanLabel = null,
	string? DebtorLabel = null,
	Guid? PayoutAccountId = null
);
