using System.Text.Json;
using System.Text.Json.Serialization;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Json;

/// <summary>
/// Source-generated serialisation. The reflection-based serialiser is
/// RequiresUnreferencedCode, so on a trimmed and AOT-published app it is not
/// an option at all — this is the difference between a build that warns and a
/// release that throws on the first response.
///
/// Enums travel as strings, matching the API's own JsonStringEnumConverter, so
/// adding a state on the server cannot shift the meaning of an existing one.
/// </summary>
[JsonSourceGenerationOptions(
	PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
	UseStringEnumConverter = true
)]
[JsonSerializable(typeof(PaymentResponse))]
[JsonSerializable(typeof(IReadOnlyList<BankConnectionResponse>))]
[JsonSerializable(typeof(IReadOnlyList<BankInstitutionResponse>))]
[JsonSerializable(typeof(BankAuthorizeRequest))]
[JsonSerializable(typeof(BankAuthorizeResponse))]
[JsonSerializable(typeof(IReadOnlyList<PaymentResponse>))]
[JsonSerializable(typeof(CreatePaymentRequest))]
[JsonSerializable(typeof(SignInRequest))]
[JsonSerializable(typeof(SignInResponse))]
[JsonSerializable(typeof(AppSignInExchangeRequest))]
[JsonSerializable(typeof(IReadOnlyList<string>))]
[JsonSerializable(typeof(UserResponse))]
[JsonSerializable(typeof(RegisterRequest))]
[JsonSerializable(typeof(ForgotPasswordRequest))]
[JsonSerializable(typeof(PayoutAccountResponse))]
[JsonSerializable(typeof(IReadOnlyList<PayoutAccountResponse>))]
[JsonSerializable(typeof(CreatePayoutAccountRequest))]
[JsonSerializable(typeof(NotificationSourceResponse))]
[JsonSerializable(typeof(IReadOnlyList<NotificationSourceResponse>))]
[JsonSerializable(typeof(EnableDetectionRequest))]
[JsonSerializable(typeof(ProbeKeywordsRequest))]
[JsonSerializable(typeof(PaymentLinkEventResponse))]
[JsonSerializable(typeof(IReadOnlyList<PaymentLinkEventResponse>))]
[JsonSerializable(typeof(UpdateProfileRequest))]
[JsonSerializable(typeof(ApiKeyResponse))]
[JsonSerializable(typeof(IReadOnlyList<ApiKeyResponse>))]
[JsonSerializable(typeof(CreateApiKeyRequest))]
[JsonSerializable(typeof(IssuedApiKeyResponse))]
[JsonSerializable(typeof(IngestionStatusResponse))]
[JsonSerializable(typeof(OwnerSummaryResponse))]
[JsonSerializable(typeof(PlanResponse))]
[JsonSerializable(typeof(CurrencyTotalResponse))]
[JsonSerializable(typeof(ExtractionTemplateResponse))]
[JsonSerializable(typeof(IReadOnlyList<ExtractionTemplateResponse>))]
[JsonSerializable(typeof(CreateExtractionTemplateRequest))]
[JsonSerializable(typeof(PaymentNoticeResponse))]
[JsonSerializable(typeof(IReadOnlyList<PaymentNoticeResponse>))]
[JsonSerializable(typeof(CreateScheduleRequest))]
[JsonSerializable(typeof(ScheduleResponse))]
[JsonSerializable(typeof(IReadOnlyList<ScheduleResponse>))]
[JsonSerializable(typeof(PaymentCodeResponse))]
[JsonSerializable(typeof(IReadOnlyList<PaymentCodeResponse>))]
[JsonSerializable(typeof(SavePaymentCodeRequest))]
[JsonSerializable(typeof(ProfileResponse))]
[JsonSerializable(typeof(SaveProfileRequest))]
[JsonSerializable(typeof(SetPasscodeRequest))]
[JsonSerializable(typeof(SlugAvailabilityResponse))]
[JsonSerializable(typeof(ConnectedMailboxResponse))]
[JsonSerializable(typeof(IReadOnlyList<ConnectedMailboxResponse>))]
[JsonSerializable(typeof(IReadOnlyList<InboxEntryResponse>))]
[JsonSerializable(typeof(CreateConnectedMailboxRequest))]
[JsonSerializable(typeof(GmailAuthorizeRequest))]
[JsonSerializable(typeof(GmailAuthorizeResponse))]
[JsonSerializable(typeof(DirectMailboxStatusResponse))]
[JsonSerializable(typeof(WalletStatusResponse))]
internal sealed partial class StoCashJsonContext : JsonSerializerContext;
