namespace StoCash.Domain.Payments;

/// <summary>
/// The collection side of a payment and the integrator's labels on it
/// (reference, metadata) and the hosted checkout's return URLs, set once at
/// creation.
/// </summary>
public sealed record PaymentCollection(
	DateOnly? DueDate = null,
	string? PayerEmail = null,
	bool RemindersEnabled = true,
	Guid? ScheduleId = null,
	Guid? PaymentCodeId = null,
	string? Reference = null,
	IReadOnlyDictionary<string, string>? Metadata = null,
	string? SuccessUrl = null,
	string? CancelUrl = null
);
