using StoCash.Domain.Identity;
using StoCash.Domain.Internal;

namespace StoCash.Domain.Payments;

/// <summary>
/// Collecting a payment rather than just waiting for it: a date it falls due
/// by, the payer's address for reminders, and the schedule it came from when
/// it is one instalment of many. All optional — a payment with none of them
/// behaves exactly as before.
/// </summary>
public sealed partial class Payment
{
	/// <summary>The instalment series this belongs to; null for a one-off request.</summary>
	public Guid? ScheduleId { get; private set; }

	/// <summary>The payment code whose public link created this payment, if any.</summary>
	public Guid? PaymentCodeId { get; private set; }

	/// <summary>
	/// The integrator's own id for what is being paid — an order, a form
	/// response — as the link carried it. A label the payer could have typed,
	/// never an identity, and never used for matching a transfer.
	/// </summary>
	public string? Reference { get; private set; }

	public const int ReferenceMaxLength = 100;

	/// <summary>The integrator's own labels; see <see cref="PaymentMetadata"/>.</summary>
	public IReadOnlyDictionary<string, string>? Metadata { get; private set; }

	public DateOnly? DueDate { get; private set; }

	/// <summary>
	/// Where reminders go. Personal data, stored only because the owner asked
	/// for reminders; never shown on the public page.
	/// </summary>
	public string? PayerEmail { get; private set; }

	public bool RemindersEnabled { get; private set; }

	/// <summary>Whether this payment is being chased, i.e. may cause any email at all.</summary>
	public bool IsCollected =>
		DueDate is not null || PayerEmail is not null || ScheduleId is not null;

	public void AttachCollection(PaymentCollection collection)
	{
		ArgumentNullException.ThrowIfNull(collection);

		var email = EmailAddress.NormalizeOptional(collection.PayerEmail, nameof(collection));

		var reference = TextNormalization.TrimToNull(collection.Reference);
		if (
			reference is not null
			&& (reference.Length > ReferenceMaxLength || reference.Any(char.IsControl))
		)
		{
			throw new ArgumentException(
				$"The reference must be at most {ReferenceMaxLength} printable characters.",
				nameof(collection)
			);
		}

		var metadata = PaymentMetadata.Normalize(collection.Metadata, nameof(collection));
		AttachReturnUrls(collection);

		ScheduleId = collection.ScheduleId;
		PaymentCodeId = collection.PaymentCodeId;
		Reference = reference;
		Metadata = metadata;
		DueDate = collection.DueDate;
		PayerEmail = email;
		// Reminders need somewhere to go; asking for them without an address
		// is quietly the same as not asking.
		RemindersEnabled = collection.RemindersEnabled && email is not null;
	}

	/// <summary>
	/// The owner says it was paid — in cash, or into an account nothing
	/// watches. From Pending or from review alike; a person's word settles it.
	/// </summary>
	public bool MarkPaidManually(DateTimeOffset now)
	{
		if (Status is not (PaymentStatus.Pending or PaymentStatus.NeedsReview))
		{
			return false;
		}

		Status = PaymentStatus.Paid;
		PaidAt = now;
		Evidence = SettlementEvidence.Manual;
		QueueCallback(PaymentEventType.Paid, now);
		return true;
	}
}
