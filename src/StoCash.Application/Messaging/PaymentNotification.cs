namespace StoCash.Application.Messaging;

/// <summary>
/// What a parser managed to extract from one notification message. Every
/// field except <see cref="ReceivedAt"/> is optional: real notifications
/// routinely omit the token (causale), the IBAN, or both, and reconciliation
/// decides what can still be matched from what survived.
/// </summary>
public sealed record PaymentNotification(
	string? Provider,
	string? Token,
	decimal? Amount,
	string? Currency,
	string? Iban,
	string? Debtor,
	DateTimeOffset ReceivedAt
);
