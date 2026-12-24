using System.Text.Json;
using System.Text.Json.Serialization;

namespace StoCash.Banking.EnableBanking;

internal sealed record AspspList(List<Aspsp> Aspsps);

internal sealed record Aspsp(
	string Name,
	string Country,
	List<string>? PsuTypes,
	int? MaximumConsentValidity
);

internal sealed record AuthRequest(
	AuthAccess Access,
	AuthAspsp Aspsp,
	string State,
	string RedirectUrl,
	string PsuType
);

internal sealed record AuthAccess(string ValidUntil);

internal sealed record AuthAspsp(string Name, string Country);

internal sealed record AuthResponse(string Url);

internal sealed record SessionRequest(string Code);

internal sealed record SessionResponse(
	string SessionId,
	List<SessionAccount> Accounts,
	AuthAccess Access,
	AuthAspsp? Aspsp
);

internal sealed record SessionAccount(
	string Uid,
	AccountId? AccountId,
	string? Name,
	string Currency
);

internal sealed record AccountId(string? Iban);

/// <summary>
/// A page of transactions, each kept as raw JSON: bank data is messy, so one
/// transaction with an odd field is skipped by <see cref="CreditReader"/>
/// rather than failing the page.
/// </summary>
internal sealed record TransactionPage(List<JsonElement>? Transactions, string? ContinuationKey);

/// <summary>Source-generated, snake_case like Enable Banking's API.</summary>
[JsonSourceGenerationOptions(
	PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
	DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
)]
[JsonSerializable(typeof(AspspList))]
[JsonSerializable(typeof(AuthRequest))]
[JsonSerializable(typeof(AuthResponse))]
[JsonSerializable(typeof(SessionRequest))]
[JsonSerializable(typeof(SessionResponse))]
[JsonSerializable(typeof(TransactionPage))]
[JsonSerializable(typeof(string))]
internal sealed partial class EnableBankingJsonContext : JsonSerializerContext;
