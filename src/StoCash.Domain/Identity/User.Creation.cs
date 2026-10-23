using StoCash.Domain.Internal;

namespace StoCash.Domain.Identity;

/// <summary>
/// The four ways a user comes into existence: signing up with a password,
/// signing up through an external provider, being invited as a guest, and
/// being read back out of the database.
///
/// Grouped because the three real ones differ only in which of the same
/// fields they set, and seeing them side by side is what makes the
/// guest-to-registered upgrade path obvious.
/// </summary>
public sealed partial class User
{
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
		string? defaultCallbackUrl,
		string? webhookSecret = null,
		DateTimeOffset? webhookSecretIssuedAt = null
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
			WebhookSecret = webhookSecret,
			WebhookSecretIssuedAt = webhookSecretIssuedAt,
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
