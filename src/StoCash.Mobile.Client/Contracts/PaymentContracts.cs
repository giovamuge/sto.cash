using StoCash.Domain.Payments;

namespace StoCash.Mobile.Client.Contracts;

/// <summary>
/// The wire shapes of StoCash.Api, mirrored for the phone.
///
/// Mirrored rather than referenced: StoCash.Api carries a FrameworkReference
/// to ASP.NET Core, which a mobile head cannot take. What is *not* duplicated
/// is anything with meaning — <see cref="PaymentStatus"/> comes from the
/// domain, so the set of states has exactly one definition in the repository.
/// </summary>
public sealed record PaymentResponse(
	Guid Id,
	string Token,
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban,
	PaymentStatus Status,
	DateTimeOffset CreatedAt,
	DateTimeOffset ExpiresAt,
	DateTimeOffset? PaidAt,
	string? CallbackUrl,
	DateTimeOffset? CallbackNotifiedAt,
	Guid? PayoutAccountId,
	string? PayerName,
	string? Description,
	DateOnly? DueDate,
	string? PayerEmail,
	bool RemindersEnabled,
	Guid? ScheduleId,
	SettlementEvidence? Evidence = null
);

public sealed record CreatePaymentRequest(
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban = null,
	string? PayerName = null,
	Guid? PayoutAccountId = null,
	string? Description = null,
	DateOnly? DueDate = null,
	string? PayerEmail = null,
	bool Reminders = true
);

public sealed record PaymentNoticeResponse(NoticeKind Kind, DateTimeOffset SentAt);

public sealed record SignInRequest(string Email, string Password);

public sealed record SignInResponse(string Token, UserResponse User);

/// <summary>The handoff code from the <c>stocash://auth</c> link, and the verifier only this app holds.</summary>
public sealed record AppSignInExchangeRequest(string Code, string Verifier);

public sealed record UserResponse(
	Guid Id,
	string Email,
	string? DisplayName,
	bool EmailVerified,
	bool CanSignInWithPassword,
	string? DefaultCallbackUrl
);
