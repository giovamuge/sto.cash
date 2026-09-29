using StoCash.Domain.Payments;

namespace StoCash.Api.Contracts;

/// <summary>One email a payment caused: which kind, and when it went out.</summary>
public sealed record PaymentNoticeResponse(NoticeKind Kind, DateTimeOffset SentAt)
{
	public static PaymentNoticeResponse FromDomain(PaymentNotice notice) =>
		new(notice.Kind, notice.SentAt);
}
