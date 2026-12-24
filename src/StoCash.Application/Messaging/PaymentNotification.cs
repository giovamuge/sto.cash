using StoCash.Domain.Payments;

namespace StoCash.Application.Messaging;

/// <summary>
/// What a parser managed to extract from one notification message. Every
/// field except <see cref="ReceivedAt"/> is optional: real notifications
/// routinely omit the token (causale), the IBAN, or both, and reconciliation
/// decides what can still be matched from what survived.
///
/// The positional fields are the original deterministic extraction. The
/// init-only ones below are what a semantic parser adds on top: the role each
/// number plays, who the counterparty is, and how much of it can be trusted.
/// They default to "no opinion" plus <see cref="NotificationConfidence.Certain"/>,
/// so a notification built the old way reconciles exactly as it always did.
/// </summary>
public sealed record PaymentNotification(
	string? Provider,
	string? Token,
	decimal? Amount,
	string? Currency,
	string? Iban,
	string? Debtor,
	DateTimeOffset ReceivedAt
)
{
	public TransactionKind Kind { get; init; } = TransactionKind.Unknown;

	/// <summary>Who received the money, when the notification names them.</summary>
	public string? Beneficiary { get; init; }

	/// <summary>The causale / description / memo, verbatim.</summary>
	public string? Reference { get; init; }

	/// <summary>The provider's own identifier for the movement (TRN, CRO, ...).</summary>
	public string? TransactionId { get; init; }

	/// <summary>
	/// When the movement happened according to the notification, as opposed to
	/// when the mail arrived. Null whenever no date could be attributed to the
	/// transaction itself — an email full of dates is not an email with a
	/// transaction date.
	/// </summary>
	public DateTimeOffset? TransactionDate { get; init; }

	/// <summary>A charge quoted alongside the transfer, kept out of <see cref="Amount"/>.</summary>
	public decimal? Fee { get; init; }

	/// <summary>
	/// An account balance quoted alongside the transfer, kept out of
	/// <see cref="Amount"/>.
	/// </summary>
	public decimal? Balance { get; init; }

	public NotificationConfidence Confidence { get; init; } = NotificationConfidence.Certain;

	/// <summary>Where the signal came from: an email unless a bank feed says otherwise.</summary>
	public SettlementEvidence Evidence { get; init; } = SettlementEvidence.Email;
}
