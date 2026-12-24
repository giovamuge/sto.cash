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
	/// The connection is checked again when it is opened, by
	/// <see cref="ConnectAsync"/>.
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
			return PublicAddress.Contains(literal);
		}

		try
		{
			var addresses = await Dns.GetHostAddressesAsync(uri.Host, cancellationToken);
			return addresses.Length > 0 && Array.TrueForAll(addresses, PublicAddress.Contains);
		}
		catch (SocketException)
		{
			return false;
		}
	}

	/// <summary>
	/// Opens the connection a delivery is sent on, to an address checked here
	/// and not looked up again. <see cref="IsAllowedAsync"/> alone would leave
	/// a gap: a name can answer with a public address when it is asked and a
	/// private one a moment later, when the request is made.
	/// </summary>
	public async ValueTask<Stream> ConnectAsync(
		SocketsHttpConnectionContext context,
		CancellationToken cancellationToken
	)
	{
		var addresses = await Dns.GetHostAddressesAsync(
			context.DnsEndPoint.Host,
			cancellationToken
		);

		if (RestrictsPrivateDestinations && !Array.TrueForAll(addresses, PublicAddress.Contains))
		{
			throw new HttpRequestException("The destination is not a public address.");
		}

		var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
		try
		{
			await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
			return new NetworkStream(socket, ownsSocket: true);
		}
		catch
		{
			socket.Dispose();
			throw;
		}
	}
}
