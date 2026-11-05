using System.Net;
using StoCash.Api.Hosting;

namespace StoCash.Api.Tests;

/// <summary>
/// Who a rate limit counts. An IPv6 connection holds a whole /64, so counting
/// full addresses would hand each request a fresh bucket.
/// </summary>
public class CallerKeyTests
{
	[Fact]
	public void Addresses_in_one_IPv6_slash64_share_a_bucket()
	{
		var first = EdgeServiceCollectionExtensions.CallerKey(IPAddress.Parse("2001:db8:1:2::1"));
		var second = EdgeServiceCollectionExtensions.CallerKey(
			IPAddress.Parse("2001:db8:1:2:ffff:ffff:ffff:ffff")
		);
		var elsewhere = EdgeServiceCollectionExtensions.CallerKey(
			IPAddress.Parse("2001:db8:1:3::1")
		);

		Assert.Equal(first, second);
		Assert.NotEqual(first, elsewhere);
	}

	[Fact]
	public void IPv4_is_counted_per_address_also_when_mapped_to_IPv6()
	{
		Assert.Equal(
			"203.0.113.7",
			EdgeServiceCollectionExtensions.CallerKey(IPAddress.Parse("::ffff:203.0.113.7"))
		);
		Assert.NotEqual(
			EdgeServiceCollectionExtensions.CallerKey(IPAddress.Parse("203.0.113.7")),
			EdgeServiceCollectionExtensions.CallerKey(IPAddress.Parse("203.0.113.8"))
		);
	}
}
