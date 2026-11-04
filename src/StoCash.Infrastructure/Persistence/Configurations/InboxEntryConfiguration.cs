using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Mailboxes;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class InboxEntryConfiguration : IEntityTypeConfiguration<InboxEntry>
{
	public void Configure(EntityTypeBuilder<InboxEntry> builder)
	{
		builder.HasKey(entry => entry.Id);

		// A retried poll replays the same message: one entry per message.
		builder.HasIndex(entry => new { entry.ConnectedMailboxId, entry.MessageKey }).IsUnique();

		// The owner's inbox, newest first, a page at a time.
		builder.HasIndex(entry => new
		{
			entry.OwnerUserId,
			entry.ConnectedMailboxId,
			entry.ReceivedAt,
			entry.Id,
		});

		builder.Property(entry => entry.MessageKey).IsRequired().HasMaxLength(64);
		builder.Property(entry => entry.From).IsRequired().HasMaxLength(InboxEntry.MaxFromLength);
		builder.Property(entry => entry.Subject).HasMaxLength(InboxEntry.MaxSubjectLength);
		builder.Property(entry => entry.Body).HasMaxLength(InboxEntry.MaxBodyLength);
		builder.Property(entry => entry.Outcome).HasMaxLength(InboxEntry.MaxOutcomeLength);
		builder.Property(entry => entry.Kind).HasConversion<string>().HasMaxLength(24);

		// What the purge scans, once per run: the entries past their retention,
		// and the bodies past theirs — a filtered index, since most entries
		// never had a body.
		builder.HasIndex(entry => entry.ExpiresAt);
		builder.HasIndex(entry => entry.BodyExpiresAt).HasFilter("\"BodyExpiresAt\" IS NOT NULL");
	}
}
