using System.Net;
using System.Net.Sockets;

namespace StoCash.Application.Webhooks;

/// <summary>
/// Whether an address belongs to the public internet: everything reserved for
/// a machine, a private network, a carrier or a protocol is not.
/// </summary>
public static class PublicAddress
{
	private static readonly IPNetwork[] Reserved =
	[
		IPNetwork.Parse("0.0.0.0/8"),
		IPNetwork.Parse("10.0.0.0/8"),
		IPNetwork.Parse("100.64.0.0/10"), // carrier NAT, overlay networks, some clouds' metadata
		IPNetwork.Parse("127.0.0.0/8"),
		IPNetwork.Parse("169.254.0.0/16"), // link-local, cloud metadata
		IPNetwork.Parse("172.16.0.0/12"),
		IPNetwork.Parse("192.0.0.0/24"),
		IPNetwork.Parse("192.168.0.0/16"),
		IPNetwork.Parse("198.18.0.0/15"),
		IPNetwork.Parse("224.0.0.0/3"), // multicast, reserved, broadcast
	];

	/// <summary>The only IPv6 block handed out for the internet.</summary>
	private static readonly IPNetwork GlobalIPv6 = IPNetwork.Parse("2000::/3");

	/// <summary>Both carry an IPv4 address inside, which would go unread.</summary>
	private static readonly IPNetwork[] Tunnels =
	[
		IPNetwork.Parse("2001::/32"),
		IPNetwork.Parse("2002::/16"),
	];

	public static bool Contains(IPAddress address)
	{
		if (address.IsIPv4MappedToIPv6)
		{
			address = address.MapToIPv4();
		}

		return address.AddressFamily == AddressFamily.InterNetworkV6
			? GlobalIPv6.Contains(address)
				&& !Array.Exists(Tunnels, network => network.Contains(address))
			: !Array.Exists(Reserved, network => network.Contains(address));
	}
}
