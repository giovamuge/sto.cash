namespace StoCash.Domain.Identity;

/// <summary>
/// Outcome of checking a password against a stored hash. Distinguishing
/// "correct, but stored with outdated parameters" from plain success is what
/// makes it possible to raise the hashing cost later: the caller rehashes
/// transparently on the next successful sign-in instead of forcing a reset.
/// </summary>
public enum PasswordVerificationResult
{
	Failed = 0,
	Success = 1,
	SuccessRehashNeeded = 2,
}
