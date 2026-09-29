namespace StoCash.Domain.Payments;

/// <summary>
/// A way the payer can settle. Stored by number and mapped explicitly, so
/// adding one never renumbers the existing values in the database.
/// </summary>
public enum PaymentMethod
{
	/// <summary>SEPA credit transfer, offered as an EPC069-12 QR code.</summary>
	SepaTransfer = 0,

	PayPal = 1,

	Satispay = 2,

	Revolut = 3,
}
