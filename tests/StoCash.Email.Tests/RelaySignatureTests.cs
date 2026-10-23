using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using StoCash.Email.Inbound;

namespace StoCash.Email.Tests;

/// <summary>
/// What a pushed message has to prove before anything reads it. The recipient
/// is signed alongside the body because it is what attributes a message: a
/// valid body re-addressed to somebody else must fail exactly like a forgery.
/// </summary>
public class RelaySignatureTests
{
	private const string Secret = "relay-secret";
	private const string Recipient = "v1abcdefghijklmn@in.sto.cash";

	private static readonly DateTimeOffset Now = new(2026, 9, 30, 12, 0, 0, TimeSpan.Zero);

	private static readonly string Digest = RelaySignature.BodyDigest(
		SHA256.HashData(Encoding.UTF8.GetBytes("From: bank@example.com\r\n\r\nbody"))
	);

	private static string Timestamp(DateTimeOffset at) =>
		at.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

	private static RelaySignatureCheck Check(
		string recipient,
		string digest,
		string timestamp,
		string signature
	) => RelaySignature.Verify(Secret, timestamp, recipient, digest, signature, Now);

	[Fact]
	public void TheRelaysOwnSignature_IsValid()
	{
		var timestamp = Timestamp(Now);
		var signature = RelaySignature.Sign(Secret, timestamp, Recipient, Digest);

		Assert.Equal(RelaySignatureCheck.Valid, Check(Recipient, Digest, timestamp, signature));
	}

	[Fact]
	public void ASignatureInUpperCaseHex_IsStillValid()
	{
		var timestamp = Timestamp(Now);
		var signature = RelaySignature
			.Sign(Secret, timestamp, Recipient, Digest)
			.ToUpperInvariant();

		Assert.Equal(RelaySignatureCheck.Valid, Check(Recipient, Digest, timestamp, signature));
	}

	[Fact]
	public void AGenuineMessageReaddressedToAnotherAccount_IsRejected()
	{
		var timestamp = Timestamp(Now);
		var signature = RelaySignature.Sign(Secret, timestamp, Recipient, Digest);

		Assert.Equal(
			RelaySignatureCheck.Invalid,
			Check("v1zzzzzzzzzzzzzz@in.sto.cash", Digest, timestamp, signature)
		);
	}

	[Fact]
	public void AnAlteredBody_IsRejected()
	{
		var timestamp = Timestamp(Now);
		var signature = RelaySignature.Sign(Secret, timestamp, Recipient, Digest);
		var altered = RelaySignature.BodyDigest(SHA256.HashData("altered"u8));

		Assert.Equal(RelaySignatureCheck.Invalid, Check(Recipient, altered, timestamp, signature));
	}

	[Fact]
	public void ASignatureMadeWithAnotherSecret_IsRejected()
	{
		var timestamp = Timestamp(Now);
		var signature = RelaySignature.Sign("guessed", timestamp, Recipient, Digest);

		Assert.Equal(RelaySignatureCheck.Invalid, Check(Recipient, Digest, timestamp, signature));
	}

	[Theory]
	[InlineData(-6)]
	[InlineData(6)]
	public void ARequestOutsideTheWindow_IsStale(int minutes)
	{
		var timestamp = Timestamp(Now.AddMinutes(minutes));
		var signature = RelaySignature.Sign(Secret, timestamp, Recipient, Digest);

		Assert.Equal(RelaySignatureCheck.Stale, Check(Recipient, Digest, timestamp, signature));
	}

	/// <summary>
	/// Computed by deploy/cloudflare/email-worker.js's own helpers under Node.
	/// The relay and this check are written in two languages; a fixed vector
	/// is what stops one side changing the signed string without the other.
	/// </summary>
	[Fact]
	public void TheWorkersSignature_MatchesThisOne()
	{
		Assert.Equal("fe2e11f2261290e60d31a0aa36f6c334584fcde746522536edf2b3217783aab5", Digest);
		Assert.Equal(
			"9844e455e87135e0e692522b5cf789c5d39ddfbf746194e23664a5f2a67e0930",
			RelaySignature.Sign(Secret, "1790769600", Recipient, Digest)
		);
	}

	[Fact]
	public void AMissingHeader_IsReportedAsMissing()
	{
		Assert.Equal(
			RelaySignatureCheck.Missing,
			RelaySignature.Verify(Secret, Timestamp(Now), Recipient, Digest, null, Now)
		);
	}
}
