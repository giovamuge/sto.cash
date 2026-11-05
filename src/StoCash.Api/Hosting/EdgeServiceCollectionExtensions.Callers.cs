using System.Threading.RateLimiting;
using Microsoft.Extensions.Configuration;

namespace StoCash.Api.Hosting;

// Who a caller is, for counting and for trusting a proxy's word.
public static partial class EdgeServiceCollectionExtensions
{
	private static Func<HttpContext, RateLimitPartition<string>> PerCaller(int permitsPerMinute) =>
		context =>
			RateLimitPartition.GetFixedWindowLimiter(
				CallerKey(context.Connection.RemoteIpAddress),
				_ => new FixedWindowRateLimiterOptions
				{
					PermitLimit = permitsPerMinute,
					Window = TimeSpan.FromMinutes(1),
				}
			);

	/// <summary>
	/// Who the caller is, for counting. An IPv6 address is counted by its /64:
	/// one connection routinely holds the whole prefix, and keyed on the full
	/// address every request could come from a fresh one.
	/// </summary>
	public static string CallerKey(System.Net.IPAddress? address)
	{
		if (address is null)
		{
			return "unknown";
		}

		if (address.IsIPv4MappedToIPv6)
		{
			address = address.MapToIPv4();
		}

		if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6)
		{
			return address.ToString();
		}

		Span<byte> bytes = stackalloc byte[16];
		address.TryWriteBytes(bytes, out _);
		bytes[8..].Clear();
		return new System.Net.IPAddress(bytes).ToString() + "/64";
	}

	private static List<System.Net.IPNetwork> TrustedNetworks(IConfiguration configuration) =>
		[
			.. (configuration.GetSection(TrustedNetworksKey).Get<string[]>() ?? []).Select(
				System.Net.IPNetwork.Parse
			),
		];
}
