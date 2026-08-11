namespace StoCash.Application.Configuration;

public enum DeploymentMode
{
	/// <summary>
	/// StoCash operates the ingestion mailbox on behalf of many customers.
	/// A customer's own mailbox filter forwards notifications there, so a
	/// NotificationSource needs its OTP self-test to prove that untrusted
	/// forwarding hop actually works before it is trusted.
	/// </summary>
	Cloud,

	/// <summary>
	/// The operator running this instance owns the ingestion mailbox
	/// directly — its IMAP credentials already prove access, whether or not
	/// a forwarding filter is even involved. There is no separate, untrusted
	/// hop to verify, so a NotificationSource is connected immediately,
	/// without an OTP probe round-trip.
	/// </summary>
	SelfHosted,
}
