namespace StoCash.Api.Contracts;

public sealed record CreatePaymentRequest(
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban = null
);
