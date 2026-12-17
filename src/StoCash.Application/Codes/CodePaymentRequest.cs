namespace StoCash.Application.Codes;

/// <summary>
/// What a visitor's link may say about a payment: labels only. None of it
/// decides an amount or an account — those belong to the code.
/// </summary>
public sealed record CodePaymentRequest(
	string? Reference = null,
	string? PayerName = null,
	string? PayerEmail = null,
	int Quantity = 1
);
