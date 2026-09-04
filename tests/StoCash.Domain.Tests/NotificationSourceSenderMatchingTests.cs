namespace StoCash.Domain.Tests;

/// <summary>
/// Which of an account's own sources a message came through. A check, not an
/// identifier — whose message it is comes from the ingest address it was
/// delivered to — but a check that has to hold at a label boundary, because
/// the alternative is that anyone who can register a domain can pick their
/// own bank.
/// </summary>
public class NotificationSourceSenderMatchingTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static NotificationSource WithPattern(string senderPattern) =>
		NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Intesa Sanpaolo",
			senderPattern,
			FilterFormat.Gmail,
			"VRFYX7K29Q4M",
			Now
		);

	[Theory]
	[InlineData("@intesasanpaolo.com", "noreply@intesasanpaolo.com")]
	[InlineData("intesasanpaolo.com", "noreply@intesasanpaolo.com")]
	[InlineData("@intesasanpaolo.com", "NoReply@IntesaSanpaolo.COM")]
	// A bank really does send from a subdomain of its own domain.
	[InlineData("@intesasanpaolo.com", "noreply@notifiche.intesasanpaolo.com")]
	[InlineData("service@paypal.com", "service@paypal.com")]
	public void Matches(string pattern, string from) =>
		Assert.True(WithPattern(pattern).MatchesSender(from));

	/// <summary>
	/// The regression. An unanchored Contains matched every one of these:
	/// "intesasanpaolo.com.attacker.tld" is a domain anybody can register, and
	/// registering it was enough to have your mail read as the bank's.
	/// </summary>
	[Theory]
	[InlineData("@intesasanpaolo.com", "noreply@intesasanpaolo.com.attacker.tld")]
	[InlineData("@intesasanpaolo.com", "noreply@xintesasanpaolo.com")]
	[InlineData("@intesasanpaolo.com", "intesasanpaolo.com@attacker.tld")]
	[InlineData("intesasanpaolo.com", "noreply@intesasanpaolo.com.attacker.tld")]
	// A pattern naming one address matches that address and nothing else.
	[InlineData("service@paypal.com", "service@paypal.com.attacker.tld")]
	[InlineData("service@paypal.com", "notservice@paypal.com")]
	[InlineData("service@paypal.com", "noreply@paypal.com")]
	public void DoesNotMatch(string pattern, string from) =>
		Assert.False(WithPattern(pattern).MatchesSender(from));

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("not-an-address")]
	public void AFromWithNoDomain_NeverMatches(string from) =>
		Assert.False(WithPattern("@intesasanpaolo.com").MatchesSender(from));

	/// <summary>
	/// Two customers of the same bank share a pattern, and that is fine — it
	/// is the ingest address, not this, that keeps their mail apart.
	/// </summary>
	[Fact]
	public void TwoSourcesMaySharePatternWithoutAmbiguityHere()
	{
		const string From = "noreply@intesasanpaolo.com";

		Assert.True(WithPattern("@intesasanpaolo.com").MatchesSender(From));
		Assert.True(WithPattern("@intesasanpaolo.com").MatchesSender(From));
	}
}
