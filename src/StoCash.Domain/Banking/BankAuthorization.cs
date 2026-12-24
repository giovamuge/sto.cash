using StoCash.Domain.Identity;

namespace StoCash.Domain.Banking;

/// <summary>
/// A consent the owner has been sent to give at their bank, waiting for the
/// bank to send the browser back. The state travels in a URL, so only its
/// digest is stored, and it is good once, briefly.
/// </summary>
public sealed class BankAuthorization
{
	public Guid Id { get; private set; }
	public Guid OwnerUserId { get; private set; }
	public string StateHash { get; private set; } = string.Empty;

	/// <summary>Where the console sends the owner afterwards: a path on its own origin.</summary>
	public string? ReturnUrl { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }
	public DateTimeOffset? ConsumedAt { get; private set; }

	private BankAuthorization() { }

	/// <returns>The authorization to store, and the state to send — never stored.</returns>
	public static (BankAuthorization Authorization, string State) Issue(
		Guid ownerUserId,
		string? returnUrl,
		DateTimeOffset now,
		TimeSpan lifetime
	)
	{
		var state = CredentialToken.Generate(CredentialToken.BankConsentPrefix);
		return (
			new BankAuthorization
			{
				Id = Guid.NewGuid(),
				OwnerUserId = ownerUserId,
				StateHash = CredentialToken.Hash(state),
				ReturnUrl = returnUrl,
				CreatedAt = now,
				ExpiresAt = now + lifetime,
			},
			state
		);
	}

	/// <returns>False when already used or expired.</returns>
	public bool TryConsume(DateTimeOffset now)
	{
		if (ConsumedAt is not null || now >= ExpiresAt)
		{
			return false;
		}

		ConsumedAt = now;
		return true;
	}
}
