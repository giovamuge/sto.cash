using StoCash.Domain.Payments;

namespace StoCash.Api.Contracts;

/// <param name="Kind">What happened on the page.</param>
/// <param name="Method">
/// Which method was chosen. Required for a MethodSelected event and ignored
/// otherwise.
/// </param>
public sealed record RecordPaymentEventRequest(
	PaymentLinkEventKind Kind,
	PaymentMethod? Method = null
);
