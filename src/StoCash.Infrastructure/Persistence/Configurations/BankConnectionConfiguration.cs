using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Banking;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class BankConnectionConfiguration : IEntityTypeConfiguration<BankConnection>
{
	public void Configure(EntityTypeBuilder<BankConnection> builder)
	{
		builder.HasKey(connection => connection.Id);

		// The sync and a disconnect can reach the same row at once.
		builder.Property<long>(RowVersionInterceptor.PropertyName).IsConcurrencyToken();

		builder.HasIndex(connection => new { connection.OwnerUserId, connection.AccountUid });
		builder.HasIndex(connection => connection.ConsentId);
		// What the sync job looks for: the connected ones.
		builder
			.HasIndex(connection => connection.DisconnectedAt)
			.HasFilter("\"DisconnectedAt\" IS NULL");

		builder.Property(connection => connection.Institution).IsRequired().HasMaxLength(200);
		builder.Property(connection => connection.Country).IsRequired().HasMaxLength(2);
		builder.Property(connection => connection.AccountUid).IsRequired().HasMaxLength(200);
		builder.Property(connection => connection.Iban).HasMaxLength(34);
		builder.Property(connection => connection.AccountName).HasMaxLength(200);
		builder.Property(connection => connection.Currency).IsRequired().HasMaxLength(3);
		builder.Property(connection => connection.ProtectedSession).IsRequired();
		builder.Ignore(connection => connection.IsConnected);
	}
}
