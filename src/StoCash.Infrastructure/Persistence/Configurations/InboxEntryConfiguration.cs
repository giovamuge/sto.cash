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

		// The owner's inbox, newest first.
		builder.HasIndex(entry => new { entry.OwnerUserId, entry.ConnectedMailboxId });

		builder.Property(entry => entry.MessageKey).IsRequired().HasMaxLength(64);
		builder.Property(entry => entry.From).IsRequired().HasMaxLength(InboxEntry.MaxFromLength);
		builder.Property(entry => entry.Subject).HasMaxLength(InboxEntry.MaxSubjectLength);
		builder.Property(entry => entry.Body).HasMaxLength(InboxEntry.MaxBodyLength);
		builder.Property(entry => entry.Outcome).HasMaxLength(InboxEntry.MaxOutcomeLength);
		builder.Property(entry => entry.Kind).HasConversion<string>().HasMaxLength(24);

		// SQLite cannot compare or sort a DateTimeOffset stored as text, and
		// these three are exactly what the inbox filters and orders on. As
		// integers (UTC ticks, offset packed below) both translate to SQL.
		builder.Property(entry => entry.ReceivedAt).HasConversion<long>();
		builder.Property(entry => entry.ExpiresAt).HasConversion<long>();
		builder.Property(entry => entry.BodyExpiresAt).HasConversion<long?>();

		// What the purge scans on every recorded message.
		builder.HasIndex(entry => entry.ExpiresAt);
	}
}
