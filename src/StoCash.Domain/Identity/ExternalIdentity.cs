namespace StoCash.Domain.Identity;

/// <summary>
/// What an external provider asserted about someone who just signed in,
/// normalized across Google, GitHub and Apple — which return this information
/// in three different shapes and in three different places.
///
/// <see cref="EmailVerified"/> is the security-critical field and the reason
/// this type exists at all. Matching an external login to an *existing*
/// account by email address is an account-takeover vector unless the provider
/// states the address is verified: anyone can put someone else's address on an
/// unverified profile. Carrying the flag alongside the address makes it
/// impossible to use one without having considered the other.
/// </summary>
/// <param name="Provider">Which provider made the assertion.</param>
/// <param name="Subject">
/// The provider's stable identifier for this person. This, not the email, is
/// the durable key: an email address can change, and Apple's can be a
/// per-application relay.
/// </param>
/// <param name="Email">The address the provider reported.</param>
/// <param name="EmailVerified">
/// Whether the provider states it verified that address. False means the
/// address may only be used to create a new account, never to claim one.
/// </param>
/// <param name="DisplayName">Optional human-readable name, when offered.</param>
public readonly record struct ExternalIdentity(
	AuthProvider Provider,
	string Subject,
	string Email,
	bool EmailVerified,
	string? DisplayName
);
