using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Payments;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PaymentNoticeConfiguration : IEntityTypeConfiguration<PaymentNotice>
{
	public void Configure(EntityTypeBuilder<PaymentNotice> builder)
	{
		builder.HasKey(notice => notice.Id);

		builder.HasIndex(notice => notice.PaymentId);

		builder
			.HasOne<Payment>()
			.WithMany()
			.HasForeignKey(notice => notice.PaymentId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
