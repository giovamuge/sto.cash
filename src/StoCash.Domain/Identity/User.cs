using StoCash.Domain.Internal;

namespace StoCash.Domain.Identity;

/// <summary>
/// An identity StoCash knows about. A user is either a *guest* — created
/// because someone added their email to a shared expense, never signed up,
/// reachable only through the payment token addressed to them — or
/// *registered*, meaning they can sign in.
///
/// Which one is carried by <see cref="RegisteredAt"/>, not by whether a
/// password exists: signing in with Google, GitHub or Apple produces a fully
/// registered user who will never have a password. The two questions "can this
/// person sign in at all" and "can they sign in with a password" are genuinely
/// different, so they are separate properties.
///
/// Keeping guests and registered users in one table is what makes the upgrade
/// path free: a guest who later signs up keeps their id, so every payment
/// already attributed to them stays attached. Modelling participants as a
/// separate entity would have made that a data migration instead of setting a
/// column.
///
/// This file is the state. How a user comes into existence is
/// <c>User.Creation.cs</c>, what can happen to one afterwards is
/// <c>User.Transitions.cs</c>, and the webhook signing key is
/// <c>User.Webhooks.cs</c>.
/// </summary>
public sealed partial class User
{
	public Guid Id { get; private set; }
	public string Email { get; private set; } = string.Empty;
	public string? DisplayName { get; private set; }

	/// <summary>
	/// Null for a guest, and also for a user who only ever signed in through
	/// an external provider.
	/// </summary>
	public string? PasswordHash { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }

	/// <summary>When the account became able to sign in. Null for a guest.</summary>
	public DateTimeOffset? RegisteredAt { get; private set; }

	/// <summary>
	/// When possession of the address was proven. Set by redeeming a
	/// verification link, or immediately at sign-up when an external provider
	/// already asserts the address is verified — asking Google's users to
	/// confirm an address Google just confirmed is friction with no security
	/// value.
	/// </summary>
	public DateTimeOffset? EmailVerifiedAt { get; private set; }

	/// <summary>
	/// Where to call when any of this user's payments is reconciled, unless the
	/// payment overrides it.
	///
	/// It lives on the user rather than being asked for again on every payment
	/// because it is a property of the integration, not of the transaction: the
	/// endpoint receiving the callback is the same one each time, and retyping
	/// it per payment is an invitation to typo one of them.
	/// </summary>
	public string? DefaultCallbackUrl { get; private set; }

	/// <summary>
	/// Signing key for this account's webhook deliveries, or null until one is
	/// issued. Stored in clear rather than as a digest, unlike every other
	/// credential here: StoCash signs with it, and a one-way hash cannot
	/// produce an HMAC. See <c>User.Webhooks.cs</c>.
	/// </summary>
	public string? WebhookSecret { get; private set; }

	public DateTimeOffset? WebhookSecretIssuedAt { get; private set; }

	public bool IsGuest => RegisteredAt is null;

	public bool CanSignInWithPassword => PasswordHash is not null;

	public bool IsEmailVerified => EmailVerifiedAt is not null;

	private User() { }
}
