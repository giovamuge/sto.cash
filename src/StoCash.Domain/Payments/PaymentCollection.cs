namespace StoCash.Domain.Payments;

/// <summary>The collection side of a payment, set once at creation.</summary>
public sealed record PaymentCollection(
	DateOnly? DueDate = null,
	string? PayerEmail = null,
	bool RemindersEnabled = true,
	Guid? ScheduleId = null,
	Guid? PaymentCodeId = null,
	string? Reference = null
);
