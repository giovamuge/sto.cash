using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Profiles;
using StoCash.Infrastructure.Persistence.Converters;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PayeeProfileConfiguration : IEntityTypeConfiguration<PayeeProfile>
{
	public void Configure(EntityTypeBuilder<PayeeProfile> builder)
	{
		builder.HasKey(profile => profile.Id);

		// Wrong passcodes tried in parallel must each count toward the lockout.
		builder.Property<long>(RowVersionInterceptor.PropertyName).IsConcurrencyToken();

		// One public page per account, for now; the slug is the public lookup.
		builder.HasIndex(profile => profile.OwnerUserId).IsUnique();
		builder.HasIndex(profile => profile.Slug).IsUnique();

		builder.Property(profile => profile.Slug).IsRequired().HasMaxLength(ProfileSlug.MaxLength);

		builder
			.Property(profile => profile.DisplayName)
			.IsRequired()
			.HasMaxLength(PayeeProfile.DisplayNameMaxLength);

		builder.Property(profile => profile.Message).HasMaxLength(PayeeProfile.MessageMaxLength);

		builder
			.Property(profile => profile.PayoutAccountIds)
			.HasConversion(GuidListConverter.Converter, GuidListConverter.Comparer)
			.IsRequired();

		builder.Property(profile => profile.AccessSecret).IsRequired();
	}
}
