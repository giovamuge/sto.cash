using StoCash.Domain.Notifications;

namespace StoCash.Mobile.Client.Contracts;

/// <summary>
/// Where money is meant to arrive. <see cref="SupportsSepaQr"/> is the API's
/// own judgement — whether it holds enough to build an EPC payload — so the
/// phone never has to re-derive the rule. <see cref="NotificationSourceId"/>
/// is the bank sender whose mail reports on it, shared with any other account
/// at that bank on the same email.
/// </summary>
public sealed record PayoutAccountResponse(
	Guid Id,
	string DisplayName,
	string? Iban,
	string? HolderName,
	string? Bic,
	string? PayPalHandle,
	string? SatispayHandle,
	string? RevolutHandle,
	bool IsDefault,
	bool SupportsSepaQr,
	Guid? NotificationSourceId,
	DateTimeOffset CreatedAt
);

public sealed record CreatePayoutAccountRequest(
	string DisplayName,
	string? Iban = null,
	string? HolderName = null,
	string? Bic = null,
	string? PayPalHandle = null,
	string? SatispayHandle = null,
	string? RevolutHandle = null
);

/// <summary>
/// A configured sender to watch for. FilterFormat and EmailConnectionState are
/// the domain's own enums, so the set of formats and states has one definition
/// across the API, the web console and the phone.
/// </summary>
public sealed record NotificationSourceResponse(
	Guid Id,
	Guid ConnectedMailboxId,
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string> ContentKeywords,
	FilterFormat FilterFormat,
	string? AmountLabel,
	string? IbanLabel,
	string? DebtorLabel,
	EmailConnectionState State,
	DateTimeOffset CreatedAt,
	DateTimeOffset? VerifiedAt,
	DateTimeOffset? FirstNotificationAt = null
);

/// <summary>
/// Turning detection on for an account: the email the bank writes to, and the
/// bank as the catalog describes it.
/// </summary>
public sealed record EnableDetectionRequest(
	Guid ConnectedMailboxId,
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string>? ContentKeywords = null,
	string? AmountLabel = null,
	string? IbanLabel = null,
	string? DebtorLabel = null
);

public sealed record RegisterRequest(string Email, string Password, string? DisplayName);

public sealed record ForgotPasswordRequest(string Email);

/// <summary>
/// One real notification a user pasted at onboarding, with {{amount}},
/// {{iban}} and {{token}} marking where those values appear in it. A bank
/// sends structurally different messages for different transaction types, so
/// a source can carry several.
/// </summary>
public sealed record ExtractionTemplateResponse(
	Guid Id,
	Guid NotificationSourceId,
	string Name,
	string BodyText,
	DateTimeOffset CreatedAt
);

public sealed record CreateExtractionTemplateRequest(string Name, string BodyText);
