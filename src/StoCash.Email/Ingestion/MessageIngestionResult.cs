using StoCash.Application.Reconciliation;

namespace StoCash.Email.Ingestion;

/// <summary>How far one inbound message got.</summary>
public enum MessageIngestionOutcome
{
	/// <summary>
	/// A forwarding self-test coming back. Absorbed before payment parsing so
	/// it can never be read as a notification.
	/// </summary>
	VerificationProbe,

	/// <summary>
	/// Nothing said whose message this is — no recipient, or one that is not a
	/// live ingest address. Discarded without reaching reconciliation, which
	/// is the whole point: with a shared destination there was nothing in an
	/// arriving message that identified a tenant, so the first customer to
	/// register a bank received everyone's notifications from it.
	/// </summary>
	Unattributable,

	/// <summary>
	/// Google's forwarding-address confirmation, absorbed so its code can be
	/// shown to the person who has to paste it back into Gmail. It is not a
	/// notification and never reaches reconciliation.
	/// </summary>
	ForwardingConfirmation,

	/// <summary>Attributed, but nothing payment-shaped could be extracted.</summary>
	NotParseable,

	/// <summary>Reconciliation ran; see its own outcome for what it decided.</summary>
	Reconciled,
}

public readonly record struct MessageIngestionResult(
	MessageIngestionOutcome Outcome,
	ReconciliationResult? Reconciliation
)
{
	public static MessageIngestionResult VerificationProbe { get; } =
		new(MessageIngestionOutcome.VerificationProbe, null);

	public static MessageIngestionResult Unattributable { get; } =
		new(MessageIngestionOutcome.Unattributable, null);

	public static MessageIngestionResult ForwardingConfirmation { get; } =
		new(MessageIngestionOutcome.ForwardingConfirmation, null);

	public static MessageIngestionResult NotParseable { get; } =
		new(MessageIngestionOutcome.NotParseable, null);

	public static MessageIngestionResult Reconciled(ReconciliationResult result) =>
		new(MessageIngestionOutcome.Reconciled, result);
}
