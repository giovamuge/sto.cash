using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoCash.Domain.Payments;

namespace StoCash.Infrastructure.Persistence.Configurations;

public sealed class PaymentLinkEventConfiguration : IEntityTypeConfiguration<PaymentLinkEvent>
{
	public void Configure(EntityTypeBuilder<PaymentLinkEvent> builder)
	{
		builder.HasKey(link => link.Id);

		// Always read as "every event for this payment, newest first", a page
		// at a time: the key is the order, so a page is a short walk of the
		// index rather than a sort.
		builder.HasIndex(link => new
		{
			link.PaymentId,
			link.OccurredAt,
			link.Id,
		});
	}
}
