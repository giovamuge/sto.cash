using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

public sealed record CreateNotificationSourceRequest(
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string>? ContentKeywords,
	FilterFormat FilterFormat,
	string MailboxAddress,
	string? AmountLabel = null,
	string? IbanLabel = null,
	string? DebtorLabel = null
);
