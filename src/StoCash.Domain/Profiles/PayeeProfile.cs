using System.Security.Cryptography;
using StoCash.Domain.Internal;

namespace StoCash.Domain.Profiles;

/// <summary>
/// A permanent public page listing how to pay someone — no amount, no
/// payment behind it. "I bought the present, send what you like" has no
/// <see cref="Payments.Payment"/> to point at; this is the link for it.
///
/// Open to anyone holding the link unless the owner sets a security code
/// (<c>PayeeProfile.Access.cs</c>). Which payout accounts it shows, and in
/// what order, is the owner's choice: a personal IBAN and a business PayPal
/// rarely belong on the same page.
/// </summary>
public sealed partial class PayeeProfile
{
	public const int DisplayNameMaxLength = 70;
	public const int MessageMaxLength = 280;

	public Guid Id { get; private set; }
	public Guid OwnerUserId { get; private set; }
	public string Slug { get; private set; } = string.Empty;
	public string DisplayName { get; private set; } = string.Empty;

	/// <summary>A line for the visitor — "Grazie! Causale: regalo Giorgio".</summary>
	public string? Message { get; private set; }

	/// <summary>The accounts shown, in the order shown.</summary>
	public IReadOnlyList<Guid> PayoutAccountIds { get; private set; } = [];

	/// <summary>An unpublished profile answers exactly like one that does not exist.</summary>
	public bool IsPublished { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset UpdatedAt { get; private set; }

	private PayeeProfile() { }

	public static PayeeProfile Create(
		Guid ownerUserId,
		string slug,
		string displayName,
		IReadOnlyList<Guid> payoutAccountIds,
		DateTimeOffset now
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		var profile = new PayeeProfile
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			IsPublished = true,
			CreatedAt = now,
			AccessSecret = RandomNumberGenerator.GetBytes(AccessSecretSize),
		};

		profile.Update(slug, displayName, null, payoutAccountIds, true, now);
		return profile;
	}

	/// <summary>
	/// Replaces everything the owner edits at once, validated before anything
	/// is assigned so a rejected edit leaves the profile as it was.
	/// </summary>
	public void Update(
		string slug,
		string displayName,
		string? message,
		IReadOnlyList<Guid> payoutAccountIds,
		bool isPublished,
		DateTimeOffset now
	)
	{
		var normalizedSlug =
			ProfileSlug.Normalize(slug)
			?? throw new ArgumentException("That link name is not available.", nameof(slug));

		var name = TextNormalization.TrimToNull(displayName);
		if (name is null || name.Length > DisplayNameMaxLength)
		{
			throw new ArgumentException("A display name is required.", nameof(displayName));
		}

		var normalizedMessage = TextNormalization.TrimToNull(message);
		if (normalizedMessage?.Length > MessageMaxLength)
		{
			throw new ArgumentException("The message is too long.", nameof(message));
		}

		if (payoutAccountIds.Count == 0)
		{
			throw new ArgumentException(
				"A profile must show at least one way to be paid.",
				nameof(payoutAccountIds)
			);
		}

		Slug = normalizedSlug;
		DisplayName = name;
		Message = normalizedMessage;
		PayoutAccountIds = [.. payoutAccountIds.Distinct()];
		IsPublished = isPublished;
		UpdatedAt = now;
	}
}
