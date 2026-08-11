using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Payments;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
	public void Configure(EntityTypeBuilder<Payment> builder)
	{
		builder.HasKey(payment => payment.Id);

		builder.Property(payment => payment.Token).IsRequired().HasMaxLength(16);

		builder.HasIndex(payment => payment.Token).IsUnique();

		builder.Property(payment => payment.Currency).IsRequired().HasMaxLength(3);

		builder.Property(payment => payment.Amount).HasPrecision(18, 2);

		builder.Property(payment => payment.ExpectedPayerIban).HasMaxLength(34);
	}
}
