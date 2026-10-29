using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

public sealed record NotificationSourceResponse(
	Guid Id,
	Guid ConnectedMailboxId,
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string> ContentKeywords,
	FilterFormat FilterFormat,
	string? AmountLabel,
	string? IbanLabel,
	string? DebtorLabel,
	EmailConnectionState State,
	Guid? PayoutAccountId,
	DateTimeOffset CreatedAt,
	DateTimeOffset? VerifiedAt,
	DateTimeOffset? FirstNotificationAt
)
{
	public static NotificationSourceResponse FromDomain(NotificationSource source) =>
		new(
			source.Id,
			source.ConnectedMailboxId,
			source.DisplayName,
			source.SenderPattern,
			source.ContentKeywords,
			source.FilterFormat,
			source.AmountLabel,
			source.IbanLabel,
			source.DebtorLabel,
			source.State,
			source.PayoutAccountId,
			source.CreatedAt,
			source.VerifiedAt,
			source.FirstNotificationAt
		);
}
