namespace StoCash.Domain.Banking;

/// <summary>
/// A credit already offered to reconciliation. Each read starts days before
/// the last one (banks book late), so the same credit comes back; without
/// this, a tokenless credit read again could settle a newer request with the
/// same amount and payer. Only a digest is kept — nothing of the credit can be
/// read back from it — and only while its day is still inside the read window.
/// </summary>
public sealed class BankCreditSeen
{
	public Guid BankConnectionId { get; private set; }

	/// <summary>SHA-256, hex, of what identifies the credit.</summary>
	public string Fingerprint { get; private set; } = string.Empty;

	/// <summary>The day it was booked: once the window has passed it, the row goes.</summary>
	public DateOnly BookingDate { get; private set; }

	private BankCreditSeen() { }

	public static BankCreditSeen Record(
		Guid connectionId,
		string fingerprint,
		DateOnly bookingDate
	) =>
		new()
		{
			BankConnectionId = connectionId,
			Fingerprint = fingerprint,
			BookingDate = bookingDate,
		};
}
