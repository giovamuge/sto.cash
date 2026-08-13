using StoCash.Domain.Payments;

namespace StoCash.Api.Contracts;

/// <summary>
/// One thing that happened on a payment's public page, as the owner sees it.
/// Carries no identifier for the payer because none is recorded — see
/// <see cref="PaymentLinkEvent"/>.
/// </summary>
public sealed record PaymentLinkEventResponse(
	PaymentLinkEventKind Kind,
	PaymentMethod? Method,
	DateTimeOffset OccurredAt
)
{
	public static PaymentLinkEventResponse FromDomain(PaymentLinkEvent link) =>
		new(link.Kind, link.Method, link.OccurredAt);
}
