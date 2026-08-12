using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;

namespace StoCash.Application.Webhooks;

/// <summary>
/// Decides whether StoCash is willing to make an outbound request to a
/// user-supplied URL.
///
/// This is the guard against server-side request forgery. The server sits
/// inside a network an outside attacker cannot reach; letting them choose the
/// destination lends them that position — cloud metadata endpoints that hand
/// out IAM credentials, admin panels bound to loopback, other machines on the
/// private network. The response never has to come back for the request itself
/// to do damage.
///
/// The rule depends on the deployment. In <see cref="DeploymentMode.SelfHosted"/>
/// the operator registers their own URLs and calling their own machine is a
/// legitimate thing to want, so nothing is blocked. In
/// <see cref="DeploymentMode.Cloud"/> the URL comes from an untrusted customer
/// and private destinations are refused.
/// </summary>
public sealed class CallbackUrlPolicy(IOptions<DeploymentOptions> deploymentOptions)
{
	private bool RestrictsPrivateDestinations =>
		deploymentOptions.Value.Mode == DeploymentMode.Cloud;

	/// <summary>
	/// Resolves the host and checks every address it answers with. Checking
	/// after resolution is what catches a public hostname pointed at a private
	/// address; a name that fails to resolve is refused rather than attempted.
	///
	/// This does not close the DNS-rebinding window between this check and the
	/// connection itself — only an egress firewall does that — but it removes
	/// the straightforward attack.
	/// </summary>
	public async Task<bool> IsAllowedAsync(
		string url,
		CancellationToken cancellationToken = default
	)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
		{
			return false;
		}

		if (!RestrictsPrivateDestinations)
		{
			return true;
		}

		if (IPAddress.TryParse(uri.Host, out var literal))
		{
			return IsPublic(literal);
		}

		try
		{
			var addresses = await Dns.GetHostAddressesAsync(uri.Host, cancellationToken);
			return addresses.Length > 0 && Array.TrueForAll(addresses, IsPublic);
		}
		catch (SocketException)
		{
			return false;
		}
	}

	private static bool IsPublic(IPAddress address)
	{
		if (address.IsIPv4MappedToIPv6)
		{
			address = address.MapToIPv4();
		}

		if (
			IPAddress.IsLoopback(address)
			|| address.Equals(IPAddress.Any)
			|| address.Equals(IPAddress.IPv6Any)
		)
		{
			return false;
		}

		if (address.AddressFamily == AddressFamily.InterNetworkV6)
		{
			// Link-local (fe80::/10) and unique-local (fc00::/7).
			return !address.IsIPv6LinkLocal && !address.IsIPv6UniqueLocal;
		}

		var octets = address.GetAddressBytes();

		return octets[0] switch
		{
			10 => false, // 10.0.0.0/8
			127 => false, // loopback
			169 when octets[1] == 254 => false, // 169.254.0.0/16 — cloud metadata
			172 when octets[1] >= 16 && octets[1] <= 31 => false, // 172.16.0.0/12
			192 when octets[1] == 168 => false, // 192.168.0.0/16
			_ => true,
		};
	}
}
