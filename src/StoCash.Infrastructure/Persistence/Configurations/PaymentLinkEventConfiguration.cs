using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Payments;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PaymentLinkEventConfiguration : IEntityTypeConfiguration<PaymentLinkEvent>
{
	public void Configure(EntityTypeBuilder<PaymentLinkEvent> builder)
	{
		builder.HasKey(link => link.Id);

		// Always read as "every event for this payment, newest first".
		builder.HasIndex(link => link.PaymentId);
	}
}
