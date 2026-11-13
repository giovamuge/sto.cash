namespace StoCash.Application.Identity;

public enum ExternalSignInResult
{
	Success = 0,

	/// <summary>
	/// The provider is not configured in this deployment, or the requested
	/// one does not exist.
	/// </summary>
	ProviderUnavailable = 1,

	/// <summary>
	/// The callback carried a state that is unknown, already spent, expired,
	/// or belongs to a different provider. All of these are the shape of a
	/// forged or replayed callback and are not distinguished.
	/// </summary>
	InvalidState = 2,

	/// <summary>The provider refused the code exchange, or returned nothing usable.</summary>
	ProviderRejected = 3,

	/// <summary>
	/// The address the provider reported already belongs to a StoCash account,
	/// but the provider does not state that it verified it. Claiming the
	/// account on that basis is an account-takeover vector, so the sign-in is
	/// refused rather than linked.
	/// </summary>
	UnverifiedEmailCollision = 4,

	/// <summary>
	/// The address belongs to an account somebody registered with a password
	/// and never proved. The provider vouches for the person signing in now,
	/// so that account was never theirs to keep: joining it would hand them an
	/// account whose password, sessions, API keys and mailboxes a stranger
	/// chose. <see cref="OAuthFlowService"/> removes it before signing in, so
	/// this is only ever seen by a caller that skipped that step.
	/// </summary>
	UnprovenAccountCollision = 5,
}
