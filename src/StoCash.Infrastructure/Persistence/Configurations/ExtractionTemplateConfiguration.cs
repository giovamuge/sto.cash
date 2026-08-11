using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Notifications;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class ExtractionTemplateConfiguration : IEntityTypeConfiguration<ExtractionTemplate>
{
	public void Configure(EntityTypeBuilder<ExtractionTemplate> builder)
	{
		builder.HasKey(template => template.Id);

		builder.Property(template => template.Name).IsRequired().HasMaxLength(200);

		builder
			.Property(template => template.BodyText)
			.IsRequired()
			.HasMaxLength(ExtractionTemplate.MaxBodyTextLength);

		builder.HasIndex(template => template.NotificationSourceId);
	}
}
