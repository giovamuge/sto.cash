using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Payouts;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PayoutAccountConfiguration : IEntityTypeConfiguration<PayoutAccount>
{
	public void Configure(EntityTypeBuilder<PayoutAccount> builder)
	{
		builder.HasKey(account => account.Id);

		builder.HasIndex(account => account.OwnerUserId);

		// At most one default per owner, whatever two requests do at once:
		// with two, the payer page could not tell which account to show.
		builder
			.HasIndex(account => account.OwnerUserId, "IX_PayoutAccounts_OwnerUserId_Default")
			.IsUnique()
			.HasFilter("\"IsDefault\" = 1");

		builder.Property(account => account.DisplayName).IsRequired().HasMaxLength(200);

		builder.Property(account => account.Iban).HasMaxLength(34);

		builder.Property(account => account.HolderName).HasMaxLength(70);

		builder.Property(account => account.Bic).HasMaxLength(11);

		builder.Property(account => account.PayPalHandle).HasMaxLength(100);

		builder.Property(account => account.SatispayHandle).HasMaxLength(100);

		builder.Property(account => account.RevolutHandle).HasMaxLength(100);

		// Read per source when the owner looks at what a bank's mail confirms.
		// No FK: the link is descriptive, and the service clears it when the
		// source goes.
		builder.HasIndex(account => account.NotificationSourceId);
	}
}
