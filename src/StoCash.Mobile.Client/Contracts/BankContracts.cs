using StoCash.Domain.Banking;

namespace StoCash.Mobile.Client.Contracts;

/// <summary>A bank account read as evidence; the session behind it stays on the server.</summary>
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
);

public sealed record BankInstitutionResponse(string Name, string Country, int? MaxConsentDays);

public sealed record BankAuthorizeRequest(
	string Institution,
	string Country,
	string? ReturnUrl = null
);

public sealed record BankAuthorizeResponse(string Url);
