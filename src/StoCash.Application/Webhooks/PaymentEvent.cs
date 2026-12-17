using System.Text.Json;
using System.Text.Json.Serialization;
using StoCash.Domain.Payments;
using StoCash.Domain.Webhooks;

namespace StoCash.Application.Webhooks;

/// <summary>
/// The body of a webhook delivery: what happened, and the payment as it is
/// when the delivery goes out. <see cref="Id"/> is the same on every retry
/// of one event, so a receiver that stores it processes each event once.
/// </summary>
/// <param name="Type">payment.paid, payment.needs_review or payment.expired.</param>
/// <param name="Livemode">False for a test payment's event.</param>
public sealed record PaymentEvent(
	string Id,
	string Type,
	DateTimeOffset CreatedAt,
	bool Livemode,
	PaymentEventData Data
)
{
	/// <summary>Null when the payment owes no event.</summary>
	public static PaymentEvent? For(Payment payment) =>
		payment is { CallbackEvent: { } type, CallbackQueuedAt: { } queuedAt }
			? new PaymentEvent(
				$"evt_{payment.Id:N}_{payment.CallbackSequence}",
				PaymentEventNames.Of(type),
				queuedAt,
				!payment.IsTest,
				PaymentEventData.From(payment)
			)
			: null;

	public string ToJson() =>
		JsonSerializer.Serialize(this, PaymentEventJsonContext.Default.PaymentEvent);
}

/// <summary>The payment, as the receiver needs it to act: never the payer's personal data.</summary>
public sealed record PaymentEventData(
	Guid Id,
	string Token,
	decimal Amount,
	string Currency,
	PaymentStatus Status,
	DateTimeOffset CreatedAt,
	DateTimeOffset ExpiresAt,
	DateTimeOffset? PaidAt,
	string? Reference,
	IReadOnlyDictionary<string, string>? Metadata,
	Guid? PaymentCodeId
)
{
	public static PaymentEventData From(Payment payment) =>
		new(
			payment.Id,
			payment.Token,
			payment.Amount,
			payment.Currency,
			payment.Status,
			payment.CreatedAt,
			payment.ExpiresAt,
			payment.PaidAt,
			payment.Reference,
			payment.Metadata,
			payment.PaymentCodeId
		);
}

[JsonSourceGenerationOptions(
	JsonSerializerDefaults.Web,
	UseStringEnumConverter = true,
	DefaultIgnoreCondition = JsonIgnoreCondition.Never
)]
[JsonSerializable(typeof(PaymentEvent))]
internal sealed partial class PaymentEventJsonContext : JsonSerializerContext;
