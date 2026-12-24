using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Codes;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PaymentCodeConfiguration : IEntityTypeConfiguration<PaymentCode>
{
	public void Configure(EntityTypeBuilder<PaymentCode> builder)
	{
		builder.HasKey(code => code.Id);

		// Visitors racing for the last payment of a limited code each count.
		builder.Property<long>(RowVersionInterceptor.PropertyName).IsConcurrencyToken();

		// The public lookup, and one meaning per code within an account.
		builder.HasIndex(code => new { code.OwnerUserId, code.Code }).IsUnique();

		// The owner's codes, newest first, a page at a time.
		builder.HasIndex(code => new
		{
			code.OwnerUserId,
			code.CreatedAt,
			code.Id,
		});

		builder.Property(code => code.Code).IsRequired().HasMaxLength(PaymentCodeValue.MaxLength);
		builder.Property(code => code.Title).IsRequired().HasMaxLength(PaymentCode.TitleMaxLength);
		builder.Property(code => code.Amount).HasPrecision(18, 2);
		builder.Property(code => code.Currency).IsRequired().HasMaxLength(3);
	}
}
