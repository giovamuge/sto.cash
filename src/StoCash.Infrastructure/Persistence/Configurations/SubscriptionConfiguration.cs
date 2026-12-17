using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Plans;

namespace StoCash.Infrastructure.Persistence.Configurations;

/// <summary>One row per account that has ever been on Pro; none for the rest.</summary>
public sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
	public void Configure(EntityTypeBuilder<Subscription> builder)
	{
		builder.HasKey(subscription => subscription.OwnerUserId);
	}
}
