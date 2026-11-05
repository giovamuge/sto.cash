using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence.Converters;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class NotificationSourceConfiguration : IEntityTypeConfiguration<NotificationSource>
{
	private const int LabelMaxLength = 100;

	public void Configure(EntityTypeBuilder<NotificationSource> builder)
	{
		builder.HasKey(source => source.Id);

		builder.HasIndex(source => source.OwnerUserId);

		// Source matching is scoped to the mailbox a message was delivered to,
		// so this is the index the ingestion path actually reads.
		builder.HasIndex(source => source.ConnectedMailboxId);

		// One source per sender on a mailbox: a second account at the same bank
		// shares it rather than adding a twin that matching could not tell
		// apart (the first match wins).
		builder
			.HasIndex(source => new { source.ConnectedMailboxId, source.SenderPattern })
			.IsUnique();

		builder.Property(source => source.DisplayName).IsRequired().HasMaxLength(200);

		builder.Property(source => source.SenderPattern).IsRequired().HasMaxLength(200);

		builder.Property(source => source.AmountLabel).HasMaxLength(LabelMaxLength);

		builder.Property(source => source.IbanLabel).HasMaxLength(LabelMaxLength);

		builder.Property(source => source.DebtorLabel).HasMaxLength(LabelMaxLength);

		builder
			.Property(source => source.ContentKeywords)
			.HasConversion(StringListConverter.Converter)
			.Metadata.SetValueComparer(StringListConverter.Comparer);
	}
}
