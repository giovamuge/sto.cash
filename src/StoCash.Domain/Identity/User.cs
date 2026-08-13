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

	public bool IsGuest => RegisteredAt is null;

	public bool CanSignInWithPassword => PasswordHash is not null;

	public bool IsEmailVerified => EmailVerifiedAt is not null;

	private User() { }

	/// <summary>A user who signed up with an email and password.</summary>
	public static User Register(
		string email,
		string? displayName,
		string passwordHash,
		DateTimeOffset now
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

		var user = CreateRegistered(email, displayName, now);
		user.PasswordHash = passwordHash;
		return user;
	}

	/// <summary>
	/// A user who signed up through an external provider. They hold no
	/// password and sign in through <see cref="ExternalLogin"/> alone, until
	/// they choose to add one.
	///
	/// Takes the whole assertion rather than loose fields so the provider's
	/// verified flag cannot be dropped on the way in: whether the address
	/// starts out verified is decided here, once, from the same object that
	/// carries the address.
	/// </summary>
	public static User RegisterExternal(ExternalIdentity identity, DateTimeOffset now)
	{
		var user = CreateRegistered(identity.Email, identity.DisplayName, now);

		if (identity.EmailVerified)
		{
			user.EmailVerifiedAt = now;
		}

		return user;
	}

	/// <summary>
	/// A placeholder for someone who was invited by email but has not signed
	/// up. They can be owed money and can pay; they cannot sign in.
	/// </summary>
	public static User Guest(string email, DateTimeOffset now) => CreateGuest(email, now);

	/// <summary>
	/// Rebuilds a user from stored columns, for the persistence layer only.
	/// It restores state that was already validated when the user was created,
	/// so it deliberately skips the creation rules rather than re-running them.
	///
	/// An explicit door like this is what reflection-free materialization
	/// costs: an ORM would reach into the private setters instead, which is
	/// exactly the reflection a Native AOT build cannot follow.
	/// </summary>
	public static User Rehydrate(
		Guid id,
		string email,
		string? displayName,
		string? passwordHash,
		DateTimeOffset createdAt,
		DateTimeOffset? registeredAt,
		DateTimeOffset? emailVerifiedAt,
		string? defaultCallbackUrl
	) =>
		new()
		{
			Id = id,
			Email = email,
			DisplayName = displayName,
			PasswordHash = passwordHash,
			CreatedAt = createdAt,
			RegisteredAt = registeredAt,
			EmailVerifiedAt = emailVerifiedAt,
			DefaultCallbackUrl = defaultCallbackUrl,
		};

	private static User CreateRegistered(string email, string? displayName, DateTimeOffset now)
	{
		var user = CreateGuest(email, now);
		user.DisplayName = TextNormalization.TrimToNull(displayName);
		user.RegisteredAt = now;
		return user;
	}

	private static User CreateGuest(string email, DateTimeOffset now) =>
		new()
		{
			Id = Guid.NewGuid(),
			Email = EmailAddress.Normalize(email, nameof(email)),
			CreatedAt = now,
		};
}
