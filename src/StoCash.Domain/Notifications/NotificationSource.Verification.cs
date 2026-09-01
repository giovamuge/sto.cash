namespace StoCash.Domain.Notifications;

/// <summary>
/// Proving a source works, and recognizing its traffic once it does.
///
/// Split from the state in <c>NotificationSource.cs</c>: how a source is
/// described is configuration the owner types, while what is here is the
/// OTP round-trip that decides whether that configuration is trusted.
/// </summary>
public sealed partial class NotificationSource
{
	/// <summary>
	/// Whether a message's From address is traffic from this source — the
	/// same substring match used to build its Gmail/Sieve filter.
	/// </summary>
	public bool MatchesSender(string fromAddress) =>
		!string.IsNullOrEmpty(fromAddress)
		&& fromAddress.Contains(SenderPattern, StringComparison.OrdinalIgnoreCase);

	public bool TryVerify(string code, DateTimeOffset now)
	{
		if (State == EmailConnectionState.Connected)
		{
			return true;
		}

		if (!string.Equals(VerificationCode, code, StringComparison.Ordinal))
		{
			return false;
		}

		State = EmailConnectionState.Connected;
		VerifiedAt = now;
		return true;
	}

	public void RegenerateVerificationCode(string verificationCode)
	{
		if (string.IsNullOrWhiteSpace(verificationCode))
		{
			throw new ArgumentException("Verification code is required.", nameof(verificationCode));
		}

		VerificationCode = verificationCode;
	}

	/// <summary>
	/// Points this source at a payout account, or clears the link when passed
	/// null. Separate from creation because the two are configured
	/// independently — an account added later can adopt a source registered
	/// before it existed.
	/// </summary>
	public void LinkToPayoutAccount(Guid? payoutAccountId) =>
		PayoutAccountId = payoutAccountId == Guid.Empty ? null : payoutAccountId;
}
