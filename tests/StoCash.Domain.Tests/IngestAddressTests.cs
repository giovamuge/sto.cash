using System.Text;

namespace StoCash.Domain.Tests;

/// <summary>
/// The address is the only thing that says whose forwarded message just
/// arrived, so what it has to guarantee is narrow and total: the same mailbox
/// always derives the same address, two mailboxes never share one, and
/// anything else that reaches the catch-all is told apart from both.
/// </summary>
public class IngestAddressTests
{
	private const string Domain = "in.sto.cash";

	private static readonly byte[] Key = Encoding.UTF8.GetBytes("a-server-key");

	[Fact]
	public void Derivation_IsStableForTheSameMailbox()
	{
		var id = Guid.NewGuid();

		Assert.Equal(IngestAddress.LocalPartFor(id, Key), IngestAddress.LocalPartFor(id, Key));
	}

	[Fact]
	public void DistinctMailboxes_DeriveDistinctAddresses()
	{
		var addresses = new HashSet<string>(StringComparer.Ordinal);

		for (var index = 0; index < 500; index++)
		{
			Assert.True(addresses.Add(IngestAddress.LocalPartFor(Guid.NewGuid(), Key)));
		}
	}

	[Fact]
	public void ADerivedAddress_ResolvesAsCurrent()
	{
		var address = IngestAddress.For(Guid.NewGuid(), Key, Domain);

		var resolution = IngestAddress.Resolve(address, Domain);

		Assert.Equal(IngestAddressStatus.Resolved, resolution.Status);
		Assert.Equal(address.Split('@')[0], resolution.LocalPart);
	}

	/// <summary>
	/// A mail server may case-fold the local part on the way through. It is our
	/// address, so we define it as case-insensitive rather than drop a real
	/// customer's notification over a hop's normalization.
	/// </summary>
	[Fact]
	public void ADerivedAddress_ResolvesRegardlessOfCase()
	{
		var address = IngestAddress.For(Guid.NewGuid(), Key, Domain);

		var resolution = IngestAddress.Resolve(address.ToUpperInvariant(), Domain);

		Assert.Equal(IngestAddressStatus.Resolved, resolution.Status);
		Assert.Equal(address.Split('@')[0], resolution.LocalPart);
	}

	/// <summary>
	/// Rotating the server key bumps the version prefix. Addresses issued under
	/// the old one must stay recognisable as ones StoCash handed out — their
	/// owner has to be told to redo the setup — rather than becoming
	/// indistinguishable from dictionary traffic against the catch-all.
	/// </summary>
	[Fact]
	public void AnAddressFromARotatedKey_ResolvesAsRetired()
	{
		var current = IngestAddress.For(Guid.NewGuid(), Key, Domain);
		var previous = $"v00{current.Split('@')[0][3..]}@{Domain}";

		var resolution = IngestAddress.Resolve(previous, Domain);

		Assert.Equal(IngestAddressStatus.Retired, resolution.Status);
	}

	[Theory]
	[InlineData("")]
	[InlineData("hello")]
	[InlineData("v01")]
	[InlineData("v01abcdefghijklmnop")]
	[InlineData("x01abcdefghijklm")]
	[InlineData("vzzabcdefghijklm")]
	[InlineData("v01abcdefghijkli")]
	[InlineData("v01abcdefghijkl-")]
	public void AMalformedLocalPart_ResolvesAsUnknown(string localPart)
	{
		var resolution = IngestAddress.Resolve($"{localPart}@{Domain}", Domain);

		Assert.Equal(IngestAddressStatus.Unknown, resolution.Status);
	}

	[Fact]
	public void AnAddressOnAnotherDomain_ResolvesAsUnknown()
	{
		var address = IngestAddress.For(Guid.NewGuid(), Key, Domain);
		var elsewhere = $"{address.Split('@')[0]}@attacker.example";

		Assert.Equal(IngestAddressStatus.Unknown, IngestAddress.Resolve(elsewhere, Domain).Status);
	}

	[Fact]
	public void AnAddressWithNoDomain_ResolvesAsUnknown()
	{
		var address = IngestAddress.For(Guid.NewGuid(), Key, Domain);

		Assert.Equal(
			IngestAddressStatus.Unknown,
			IngestAddress.Resolve(address.Split('@')[0], Domain).Status
		);
	}

	[Fact]
	public void DerivingWithoutAServerKey_Throws() =>
		Assert.Throws<ArgumentException>(() =>
			IngestAddress.LocalPartFor(Guid.NewGuid(), ReadOnlySpan<byte>.Empty)
		);
}
