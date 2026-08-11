using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Mailboxes;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class MailboxCheckpointConfiguration : IEntityTypeConfiguration<MailboxCheckpoint>
{
	public void Configure(EntityTypeBuilder<MailboxCheckpoint> builder)
	{
		builder.HasKey(checkpoint => checkpoint.Id);

		builder.Property(checkpoint => checkpoint.Folder).IsRequired().HasMaxLength(200);

		builder.HasIndex(checkpoint => checkpoint.Folder).IsUnique();
	}
}
