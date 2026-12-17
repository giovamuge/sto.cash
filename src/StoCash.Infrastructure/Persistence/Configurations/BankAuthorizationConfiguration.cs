using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Banking;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class BankAuthorizationConfiguration : IEntityTypeConfiguration<BankAuthorization>
{
	public void Configure(EntityTypeBuilder<BankAuthorization> builder)
	{
		builder.HasKey(authorization => authorization.Id);

		// Redeemed once: two callbacks racing must not both open a session.
		builder.Property<long>(RowVersionInterceptor.PropertyName).IsConcurrencyToken();

		builder.HasIndex(authorization => authorization.StateHash).IsUnique();
		builder.Property(authorization => authorization.StateHash).IsRequired().HasMaxLength(100);
		builder.Property(authorization => authorization.ReturnUrl).HasMaxLength(2048);
	}
}
