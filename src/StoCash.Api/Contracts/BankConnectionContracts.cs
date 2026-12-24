using StoCash.Application.Banking;
using StoCash.Domain.Banking;

namespace StoCash.Api.Contracts;

/// <summary>
/// A bank account StoCash reads as evidence. The session that reads it is
/// never part of this: it stays encrypted on the server.
/// </summary>
public sealed record BankConnectionResponse(
	Guid Id,
	string Institution,
	string Country,
	string? Iban,
	string? AccountName,
	string Currency,
	bool Connected,
	DateTimeOffset ConnectedAt,
	DateTimeOffset ValidUntil,
	DateTimeOffset? LastSyncedAt,
	DateTimeOffset? DisconnectedAt,
	BankDisconnectReason? DisconnectReason
)
{
	public static BankConnectionResponse FromDomain(BankConnection connection) =>
		new(
			connection.Id,
			connection.Institution,
			connection.Country,
			connection.Iban,
			connection.AccountName,
			connection.Currency,
			connection.IsConnected,
			connection.ConnectedAt,
			connection.ValidUntil,
			connection.LastSyncedAt,
			connection.DisconnectedAt,
			connection.DisconnectReason
		);
}

public sealed record BankInstitutionResponse(string Name, string Country, int? MaxConsentDays)
{
	public static BankInstitutionResponse FromApplication(BankInstitution bank) =>
		new(bank.Name, bank.Country, bank.MaxConsentDays);
}

public sealed record BankAuthorizeRequest(
	string Institution,
	string Country,
	string? ReturnUrl = null
);

public sealed record BankAuthorizeResponse(string Url);

/// <param name="Status">connected, declined, rejected, invalid_state or not_configured.</param>
public sealed record BankCallbackResponse(string Status, string? ReturnUrl, int Accounts);
