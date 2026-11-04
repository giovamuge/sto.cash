using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Schedules;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PaymentScheduleConfiguration : IEntityTypeConfiguration<PaymentSchedule>
{
	public void Configure(EntityTypeBuilder<PaymentSchedule> builder)
	{
		builder.HasKey(schedule => schedule.Id);

		// The owner's schedules, newest first, a page at a time.
		builder.HasIndex(schedule => new
		{
			schedule.OwnerUserId,
			schedule.CreatedAt,
			schedule.Id,
		});

		// The job scans only active schedules.
		builder.HasIndex(schedule => schedule.Status);

		builder.Property(schedule => schedule.Amount).HasPrecision(18, 2);
		builder.Property(schedule => schedule.Currency).IsRequired().HasMaxLength(3);
		builder.Property(schedule => schedule.Description).HasMaxLength(140);
		builder.Property(schedule => schedule.PayerName).HasMaxLength(120);
		builder.Property(schedule => schedule.PayerEmail).HasMaxLength(254);
		builder.Property(schedule => schedule.ExpectedPayerIban).HasMaxLength(34);

		builder.Ignore(schedule => schedule.NextDueDate);
	}
}
