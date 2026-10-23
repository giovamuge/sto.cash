namespace StoCash.Domain.Payments;

/// <summary>
/// One email sent about one payment. The log is what makes the job
/// idempotent — a notice already recorded is never chosen again — and it is
/// also what the owner reads back: "reminder sent on the 3rd".
///
/// It records that a message went out, never its content or the address it
/// went to, which the payment already holds.
/// </summary>
public sealed class PaymentNotice
{
	public Guid Id { get; private set; }
	public Guid PaymentId { get; private set; }
	public NoticeKind Kind { get; private set; }
	public DateTimeOffset SentAt { get; private set; }

	private PaymentNotice() { }

	public static PaymentNotice Record(Guid paymentId, NoticeKind kind, DateTimeOffset sentAt) =>
		new()
		{
			Id = Guid.NewGuid(),
			PaymentId = paymentId,
			Kind = kind,
			SentAt = sentAt,
		};
}
