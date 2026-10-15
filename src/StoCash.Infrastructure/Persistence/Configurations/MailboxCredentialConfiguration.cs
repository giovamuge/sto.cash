using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Mailboxes;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class MailboxCredentialConfiguration : IEntityTypeConfiguration<MailboxCredential>
{
	public void Configure(EntityTypeBuilder<MailboxCredential> builder)
	{
		// One credential per mailbox, gone with it.
		builder.HasKey(credential => credential.MailboxId);

		builder
			.HasOne<ConnectedMailbox>()
			.WithOne()
			.HasForeignKey<MailboxCredential>(credential => credential.MailboxId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.Property(credential => credential.AccountEmail).IsRequired().HasMaxLength(254);
		builder.Property(credential => credential.ProtectedRefreshToken).IsRequired();
		builder.Property(credential => credential.LastError).HasMaxLength(200);
		builder.Ignore(credential => credential.IsActive);
	}
}
