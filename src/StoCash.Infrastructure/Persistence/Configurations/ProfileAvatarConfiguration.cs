using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Profiles;

namespace StoCash.Infrastructure.Persistence.Configurations;

/// <summary>One picture per profile, gone with it.</summary>
public sealed class ProfileAvatarConfiguration : IEntityTypeConfiguration<ProfileAvatar>
{
	public void Configure(EntityTypeBuilder<ProfileAvatar> builder)
	{
		builder.HasKey(avatar => avatar.ProfileId);
		builder.Property(avatar => avatar.Content).IsRequired();
		builder.Property(avatar => avatar.ContentType).IsRequired().HasMaxLength(32);

		builder
			.HasOne<PayeeProfile>()
			.WithOne()
			.HasForeignKey<ProfileAvatar>(avatar => avatar.ProfileId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
