using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Banking;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class BankCreditSeenConfiguration : IEntityTypeConfiguration<BankCreditSeen>
{
	public void Configure(EntityTypeBuilder<BankCreditSeen> builder)
	{
		builder.HasKey(seen => new { seen.BankConnectionId, seen.Fingerprint });

		// Gone with the connection.
		builder
			.HasOne<BankConnection>()
			.WithMany()
			.HasForeignKey(seen => seen.BankConnectionId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.Property(seen => seen.Fingerprint).HasMaxLength(64);
	}
}
