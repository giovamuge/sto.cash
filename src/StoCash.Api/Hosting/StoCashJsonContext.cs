using System.Text.Json;
using System.Text.Json.Serialization;
using StoCash.Api.Contracts;

namespace StoCash.Api.Hosting;

/// <summary>
/// The request and response contracts, serialized by generated code instead of
/// reflection. The options are the web defaults the API always ran with
/// (camelCase, case-insensitive) and enums as strings, so the wire format is
/// the one the web console, the phone and the Postman collection already read.
/// Every type in <c>StoCash.Api.Contracts</c> is listed (a test fails when one
/// is missing), plus the arrays the list routes return: they are materialized
/// before they are returned so the declared type is one of these.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(ApiKeyResponse))]
[JsonSerializable(typeof(ConnectedMailboxResponse))]
[JsonSerializable(typeof(CreateApiKeyRequest))]
[JsonSerializable(typeof(CreateConnectedMailboxRequest))]
[JsonSerializable(typeof(CreateExtractionTemplateRequest))]
[JsonSerializable(typeof(CreateNotificationSourceRequest))]
[JsonSerializable(typeof(CreatePaymentRequest))]
[JsonSerializable(typeof(CreatePayoutAccountRequest))]
[JsonSerializable(typeof(CreateScheduleRequest))]
[JsonSerializable(typeof(DirectMailboxStatusResponse))]
[JsonSerializable(typeof(EnableDetectionRequest))]
[JsonSerializable(typeof(ExtractionTemplateResponse))]
[JsonSerializable(typeof(GmailAuthorizeRequest))]
[JsonSerializable(typeof(GmailAuthorizeResponse))]
[JsonSerializable(typeof(GmailCallbackResponse))]
[JsonSerializable(typeof(HealthResponse))]
[JsonSerializable(typeof(InboxEntryResponse))]
[JsonSerializable(typeof(IngestionStatusResponse))]
[JsonSerializable(typeof(IssuedApiKeyResponse))]
[JsonSerializable(typeof(IssuedWebhookSecretResponse))]
[JsonSerializable(typeof(NotificationSourceResponse))]
[JsonSerializable(typeof(OwnerSummaryResponse))]
[JsonSerializable(typeof(CurrencyTotalResponse))]
[JsonSerializable(typeof(PasscodeRequiredResponse))]
[JsonSerializable(typeof(PaymentLinkEventResponse))]
[JsonSerializable(typeof(PaymentNoticeResponse))]
[JsonSerializable(typeof(PaymentResponse))]
[JsonSerializable(typeof(PayoutAccountResponse))]
[JsonSerializable(typeof(ProbeKeywordsRequest))]
[JsonSerializable(typeof(ProfileResponse))]
[JsonSerializable(typeof(PublicPayeeResponse))]
[JsonSerializable(typeof(PublicPaymentResponse))]
[JsonSerializable(typeof(PublicProfileResponse))]
[JsonSerializable(typeof(ReconciliationResponse))]
[JsonSerializable(typeof(RecordPaymentEventRequest))]
[JsonSerializable(typeof(RegisterRequest))]
[JsonSerializable(typeof(ResendVerificationRequest))]
[JsonSerializable(typeof(ForgotPasswordRequest))]
[JsonSerializable(typeof(ResetPasswordRequest))]
[JsonSerializable(typeof(SaveProfileRequest))]
[JsonSerializable(typeof(ScheduleResponse))]
[JsonSerializable(typeof(SendTestEmailRequest))]
[JsonSerializable(typeof(SetPasscodeRequest))]
[JsonSerializable(typeof(SignInRequest))]
[JsonSerializable(typeof(SignInResponse))]
[JsonSerializable(typeof(SignOutEverywhereResponse))]
[JsonSerializable(typeof(SimulateEmailRequest))]
[JsonSerializable(typeof(SlugAvailabilityResponse))]
[JsonSerializable(typeof(UnlockProfileRequest))]
[JsonSerializable(typeof(UnlockProfileResponse))]
[JsonSerializable(typeof(UpdateProfileRequest))]
[JsonSerializable(typeof(UserResponse))]
[JsonSerializable(typeof(VerificationResultResponse))]
[JsonSerializable(typeof(WalletStatusResponse))]
[JsonSerializable(typeof(WebhookSecretResponse))]
[JsonSerializable(typeof(ApiKeyResponse[]))]
[JsonSerializable(typeof(ConnectedMailboxResponse[]))]
[JsonSerializable(typeof(ExtractionTemplateResponse[]))]
[JsonSerializable(typeof(InboxEntryResponse[]))]
[JsonSerializable(typeof(NotificationSourceResponse[]))]
[JsonSerializable(typeof(PaymentLinkEventResponse[]))]
[JsonSerializable(typeof(PaymentNoticeResponse[]))]
[JsonSerializable(typeof(PaymentResponse[]))]
[JsonSerializable(typeof(PayoutAccountResponse[]))]
[JsonSerializable(typeof(ScheduleResponse[]))]
[JsonSerializable(typeof(string[]))]
public sealed partial class StoCashJsonContext : JsonSerializerContext;
