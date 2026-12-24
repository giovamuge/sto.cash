using StoCash.Domain.Payments;

namespace StoCash.Mobile.Client.Contracts;

/// <summary>
/// What the payer did with the link, newest first. Kind and Method are the
/// domain's own enums, so the vocabulary here is the one the API records —
/// an "opened" event is structurally incapable of looking like a payment.
/// </summary>
public sealed record PaymentLinkEventResponse(
	PaymentLinkEventKind Kind,
	PaymentMethod? Method,
	DateTimeOffset OccurredAt
);

public sealed record UpdateProfileRequest(string? DisplayName, string? DefaultCallbackUrl);

public sealed record ApiKeyResponse(
	Guid Id,
	string Name,
	string KeyPreview,
	IReadOnlyList<string> Scopes,
	DateTimeOffset CreatedAt,
	DateTimeOffset? ExpiresAt,
	DateTimeOffset? LastUsedAt,
	DateTimeOffset? RevokedAt,
	bool Test = false
);

/// <param name="Test">A test-mode key (sk_test_…): test payments only.</param>
public sealed record CreateApiKeyRequest(
	string Name,
	IReadOnlyList<string>? Scopes,
	DateTimeOffset? ExpiresAt,
	bool Test = false
);

/// <summary>The create call is the only response that ever carries the secret.</summary>
public sealed record IssuedApiKeyResponse(ApiKeyResponse Key, string Secret);

/// <summary>
/// When mail was last processed. Null means never — which is the difference
/// between "nobody has paid" and "nothing is being read", and the reason this
/// is worth showing at all.
/// </summary>
/// <param name="DeploymentMode">"Cloud" or "SelfHosted": which onboarding steps exist.</param>
public sealed record IngestionStatusResponse(DateTimeOffset? LastIngestedAt, string DeploymentMode);

/// <summary>The counts the console shows beside its navigation, counted by the API.</summary>
/// <param name="PaymentsByStatus">Every status by name, zero where the owner has none.</param>
/// <param name="ToCollect">Pending requests summed per currency, the one with most requests first.</param>
/// <param name="Collected">Requests paid since <paramref name="CollectedSince"/>, summed per currency.</param>
public sealed record OwnerSummaryResponse(
	int Payments,
	IReadOnlyDictionary<string, int> PaymentsByStatus,
	int NeedingReview,
	int PayoutAccounts,
	int ConnectedMailboxes,
	IReadOnlyList<CurrencyTotalResponse> ToCollect,
	IReadOnlyList<CurrencyTotalResponse> Collected,
	DateTimeOffset CollectedSince
);

/// <summary>An amount in one currency and how many requests make it up.</summary>
public sealed record CurrencyTotalResponse(string Currency, decimal Amount, int Count);
