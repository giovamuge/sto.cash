namespace StoCash.Domain.Payments;

/// <summary>
/// The emails a payment can cause, stored by number. Each is sent at most once
/// per payment except <see cref="Overdue"/>, which repeats up to a limit.
/// </summary>
public enum NoticeKind
{
	/// <summary>To the payer: here is what you owe and the link to pay it.</summary>
	Request = 0,

	/// <summary>To the payer: it falls due in a few days.</summary>
	Reminder = 1,

	/// <summary>To the payer: it is past due. Repeated at an interval.</summary>
	Overdue = 2,

	/// <summary>To the payer: it arrived, thank you.</summary>
	Receipt = 3,

	/// <summary>To the owner: it arrived.</summary>
	OwnerPaid = 4,

	/// <summary>To the owner: every reminder went unanswered.</summary>
	OwnerOverdue = 5,
}
