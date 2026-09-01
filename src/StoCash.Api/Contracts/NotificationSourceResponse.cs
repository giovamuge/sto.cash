using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

public sealed record NotificationSourceResponse(
	Guid Id,
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string> ContentKeywords,
	FilterFormat FilterFormat,
	string MailboxAddress,
	string? AmountLabel,
	string? IbanLabel,
	string? DebtorLabel,
	EmailConnectionState State,
	Guid? PayoutAccountId,
	DateTimeOffset CreatedAt,
	DateTimeOffset? VerifiedAt
)
{
	public static NotificationSourceResponse FromDomain(NotificationSource source) =>
		new(
			source.Id,
			source.DisplayName,
			source.SenderPattern,
			source.ContentKeywords,
			source.FilterFormat,
			source.MailboxAddress,
			source.AmountLabel,
			source.IbanLabel,
			source.DebtorLabel,
			source.State,
			source.PayoutAccountId,
			source.CreatedAt,
			source.VerifiedAt
		);
}
