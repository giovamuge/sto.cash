using StoCash.Application.Messaging;

namespace StoCash.Email.Parsing;

/// <summary>
/// What the semantic pass understood about one message: not just the values it
/// found, but what each of them is for.
///
/// <see cref="Fee"/> and <see cref="Balance"/> are carried explicitly rather
/// than discarded. They are the amounts most likely to be mistaken for the
/// transaction, and keeping them lets the merge step notice when the
/// deterministic extraction landed on one of them.
/// </summary>
public sealed record TransactionInterpretation(
	TransactionKind Kind,
	decimal? Amount,
	string? Currency,
	decimal? Fee,
	decimal? Balance,
	string? Sender,
	string? Recipient,
	string? Reference,
	string? TransactionId,
	string? Token,
	DateTimeOffset? TransactionDate,
	NotificationConfidence Confidence
)
{
	public static TransactionInterpretation Empty { get; } =
		new(
			TransactionKind.Unknown,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			NotificationConfidence.None
		);
}
