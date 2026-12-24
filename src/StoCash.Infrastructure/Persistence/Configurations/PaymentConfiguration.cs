using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence.Converters;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
	public void Configure(EntityTypeBuilder<Payment> builder)
	{
		builder.HasKey(payment => payment.Id);

		// The worker, a relay retry and the owner can each settle the same
		// payment at once; the version makes the second of them lose.
		builder.Property<long>(RowVersionInterceptor.PropertyName).IsConcurrencyToken();

		// Every scoped read filters on the owner first, and the tokenless
		// fallback tiers additionally narrow by status — so the index carries
		// both rather than leaving the status filter to a scan.
		builder.HasIndex(payment => new { payment.OwnerUserId, payment.Status });

		builder.Property(payment => payment.Token).IsRequired().HasMaxLength(16);

		builder.HasIndex(payment => payment.Token).IsUnique();

		builder.Property(payment => payment.Currency).IsRequired().HasMaxLength(3);

		builder.Property(payment => payment.Amount).HasPrecision(18, 2);

		builder.Property(payment => payment.ExpectedPayerIban).HasMaxLength(34);

		builder.Property(payment => payment.PayerName).HasMaxLength(120);

		builder.Property(payment => payment.Description).HasMaxLength(Payment.DescriptionMaxLength);

		builder.Property(payment => payment.CallbackUrl).HasMaxLength(2048);

		builder.Property(payment => payment.PayerEmail).HasMaxLength(254);

		// The collection job reads only payments being chased; the schedule
		// page reads one schedule's instalments.
		builder.HasIndex(payment => payment.RemindersEnabled);

		// The callbacks still owed: a handful at any time, among all payments.
		builder
			.HasIndex(payment => payment.CallbackAttemptsLeft)
			.HasFilter("\"CallbackAttemptsLeft\" > 0");

		// The owner's ledger newest first, and a schedule's instalments by due
		// date, each a page at a time: the key is the order, so a page is a
		// short walk of the index rather than a sort of everything the owner has.
		builder.HasIndex(payment => new
		{
			payment.OwnerUserId,
			payment.CreatedAt,
			payment.Id,
		});
		builder.HasIndex(payment => new
		{
			payment.ScheduleId,
			payment.DueDate,
			payment.Id,
		});

		builder.Property(payment => payment.Reference).HasMaxLength(Payment.ReferenceMaxLength);
		builder.Property(payment => payment.SuccessUrl).HasMaxLength(Payment.ReturnUrlMaxLength);
		builder.Property(payment => payment.CancelUrl).HasMaxLength(Payment.ReturnUrlMaxLength);

		// One payment per code and reference: a payer reloading the link, or
		// two tabs racing, get the same payment back instead of a second one.
		builder
			.HasIndex(payment => new { payment.PaymentCodeId, payment.Reference })
			.IsUnique()
			.HasFilter("\"PaymentCodeId\" IS NOT NULL AND \"Reference\" IS NOT NULL");

		// How many of a code's payments are still waiting, against its cap.
		builder.HasIndex(payment => new { payment.PaymentCodeId, payment.Status });

		builder
			.Property(payment => payment.Metadata)
			.HasConversion(MetadataConverter.Converter)
			.Metadata.SetValueComparer(MetadataConverter.Comparer);

		// One payment per owner and Idempotency-Key: a retried create, or two
		// racing, get the first payment back.
		builder
			.Property(payment => payment.IdempotencyKey)
			.HasMaxLength(Payment.IdempotencyKeyMaxLength);
		builder.Property(payment => payment.IdempotencyFingerprint).HasMaxLength(64);
		builder
			.HasIndex(payment => new { payment.OwnerUserId, payment.IdempotencyKey })
			.IsUnique()
			.HasFilter("\"IdempotencyKey\" IS NOT NULL");

		// Test payments are out of every query unless one asks for them by
		// name: no notification can settle one, no total counts one, no
		// reminder chases one. Forgetting to ask hides test data; it never
		// mixes it into live data.
		builder.HasQueryFilter(PaymentFilters.Live, payment => !payment.IsTest);

		builder.Ignore(payment => payment.IsCollected);
		builder.Ignore(payment => payment.HasCallback);
	}
}
