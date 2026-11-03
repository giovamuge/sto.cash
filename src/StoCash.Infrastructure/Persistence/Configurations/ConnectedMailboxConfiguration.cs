using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Mailboxes;
using StoCash.Infrastructure.Persistence.Converters;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class ConnectedMailboxConfiguration : IEntityTypeConfiguration<ConnectedMailbox>
{
	public void Configure(EntityTypeBuilder<ConnectedMailbox> builder)
	{
		builder.HasKey(mailbox => mailbox.Id);

		builder.HasIndex(mailbox => mailbox.OwnerUserId);

		builder.Property(mailbox => mailbox.Address).IsRequired().HasMaxLength(320);

		// One address is one connected mailbox, so registering the same inbox
		// twice cannot hand its owner two ingest addresses for one inbox.
		builder.HasIndex(mailbox => new { mailbox.OwnerUserId, mailbox.Address }).IsUnique();

		builder.Property(mailbox => mailbox.IngestLocalPart).IsRequired().HasMaxLength(64);

		// The lookup on every inbound message. Filtered because rows created by
		// the migration carry an empty local part until IngestAddressBackfill
		// derives it, and several empties must not collide meanwhile.
		builder
			.HasIndex(mailbox => mailbox.IngestLocalPart)
			.IsUnique()
			.HasFilter("\"IngestLocalPart\" <> ''");

		// Google's own confirmation code, intercepted so it can be shown to
		// the person who has to paste it back into Gmail.
		builder.Property(mailbox => mailbox.ForwardingConfirmationCode).HasMaxLength(32);

		builder.Property(mailbox => mailbox.ForwardingConfirmationUrl).HasMaxLength(1024);

		// Looked up by every probe that comes back, and unique so one code can
		// only ever prove one mailbox.
		builder.Property(mailbox => mailbox.VerificationCode).HasMaxLength(16);
		builder.HasIndex(mailbox => mailbox.VerificationCode).IsUnique();

		builder
			.Property(mailbox => mailbox.ProbeKeywords)
			.HasConversion(StringListConverter.Converter)
			.Metadata.SetValueComparer(StringListConverter.Comparer);
	}
}
