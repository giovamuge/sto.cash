namespace StoCash.Domain.Identity;

/// <summary>
/// One in-flight sign-in through an external provider, from the moment the
/// user is redirected out until they come back with a code.
///
/// It exists as a row rather than an encrypted cookie because that is what
/// keeps the flow free of Data Protection — the component that makes ASP.NET
/// Core's own OAuth handlers unusable under Native AOT. It also makes the
/// state genuinely single-use, which a cookie cannot guarantee.
///
/// The state value is stored as a digest, like every other token: it comes
/// back through the browser's address bar, so it is attacker-visible in
/// transit and must not be readable straight out of the database. The PKCE
/// verifier is deliberately stored in clear — it has to be sent verbatim to
/// the provider — and is protected by being short-lived and single-use.
/// </summary>
public sealed class OAuthAuthorizationState
{
	public Guid Id { get; private set; }
	public AuthProvider Provider { get; private set; }
	public string StateHash { get; private set; } = string.Empty;
	public string CodeVerifier { get; private set; } = string.Empty;

	/// <summary>
	/// Where to send the user once they are signed in. Validated by the caller
	/// before it gets here: an unchecked value would be an open redirect.
	/// </summary>
	public string? ReturnUrl { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }
	public DateTimeOffset? ConsumedAt { get; private set; }

	private OAuthAuthorizationState() { }

	public static IssuedAuthorizationState Issue(
		AuthProvider provider,
		string? returnUrl,
		DateTimeOffset now,
		TimeSpan lifetime
	)
	{
		if (lifetime <= TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException(
				nameof(lifetime),
				"An authorization attempt must be valid for some time."
			);
		}

		var stateToken = CredentialToken.Generate(CredentialToken.OAuthStatePrefix);
		var pkce = Pkce.Generate();

		var state = new OAuthAuthorizationState
		{
			Id = Guid.NewGuid(),
			Provider = provider,
			StateHash = CredentialToken.Hash(stateToken),
			CodeVerifier = pkce.Verifier,
			ReturnUrl = returnUrl,
			CreatedAt = now,
			ExpiresAt = now + lifetime,
		};

		return new IssuedAuthorizationState(state, stateToken, pkce.Challenge);
	}

	public bool IsRedeemable(DateTimeOffset now) => ConsumedAt is null && now < ExpiresAt;

	/// <summary>
	/// Spends the attempt. Returning false for an expired or already-used
	/// state is what makes a replayed callback — the classic CSRF shape for
	/// this flow — a plain refusal.
	/// </summary>
	public bool TryConsume(DateTimeOffset now)
	{
		if (!IsRedeemable(now))
		{
			return false;
		}

		ConsumedAt = now;
		return true;
	}

	/// <summary>
	/// Rebuilds an attempt from stored columns. See <see cref="User.Rehydrate"/>
	/// for why this door exists.
	/// </summary>
	public static OAuthAuthorizationState Rehydrate(
		Guid id,
		AuthProvider provider,
		string stateHash,
		string codeVerifier,
		string? returnUrl,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt,
		DateTimeOffset? consumedAt
	) =>
		new()
		{
			Id = id,
			Provider = provider,
			StateHash = stateHash,
			CodeVerifier = codeVerifier,
			ReturnUrl = returnUrl,
			CreatedAt = createdAt,
			ExpiresAt = expiresAt,
			ConsumedAt = consumedAt,
		};
}
