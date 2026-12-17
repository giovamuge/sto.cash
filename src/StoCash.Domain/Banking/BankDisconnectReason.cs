namespace StoCash.Domain.Banking;

/// <summary>Why a bank connection stopped being read.</summary>
public enum BankDisconnectReason
{
	/// <summary>The owner disconnected it.</summary>
	Owner = 1,

	/// <summary>The consent reached its end date (PSD2: at most 180 days).</summary>
	ConsentExpired = 2,

	/// <summary>The bank or the owner withdrew the consent at the bank.</summary>
	ConsentRevoked = 3,
}
