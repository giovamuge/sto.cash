using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using StoCash.Api.Endpoints;

namespace StoCash.Api.Hosting;

/// <summary>
/// What sits between the internet and the endpoints: which proxies may say who
/// the caller is, and how often a caller may try the anonymous routes.
///
/// In production every request reaches the API through Caddy, and most of them
/// through the web server too, so the peer address is a proxy's. Keyed on
/// that, every rate limit would be one bucket shared by all visitors: a busy
/// evening locks out every payer at once, and one attacker guessing a code
/// locks the code out for everybody. The proxies listed in
/// Proxy:TrustedNetworks are allowed to name the real caller through
/// X-Forwarded-For; nobody else is believed.
/// </summary>
public static class EdgeServiceCollectionExtensions
{
	public const string TrustedNetworksKey = "Proxy:TrustedNetworks";

	/// <summary>Per caller per minute; overridable under RateLimits:*.</summary>
	public const string RateLimitsSection = "RateLimits";

	public static IServiceCollection AddStoCashEdge(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		var trusted = TrustedNetworks(configuration);
		services.Configure<ForwardedHeadersOptions>(options =>
		{
			options.ForwardedHeaders =
				ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
			options.KnownProxies.Clear();
			options.KnownIPNetworks.Clear();
			foreach (var network in trusted)
			{
				options.KnownIPNetworks.Add(network);
			}
		});

		var limits = configuration.GetSection(RateLimitsSection);
		services.AddRateLimiter(options =>
		{
			options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

			// A token is 40 bits: far too many to enumerate, but only at a
			// capped rate.
			options.AddPolicy(
				PublicPaymentEndpoints.RateLimitPolicy,
				PerCaller(limits.GetValue("PublicPaymentPerMinute", 30))
			);

			// Typing a profile's code is the one guessable thing a visitor can
			// do. The per-profile lockout stops a distributed run; this stops
			// one caller.
			options.AddPolicy(
				PublicProfileEndpoints.UnlockRateLimitPolicy,
				PerCaller(limits.GetValue("ProfileUnlockPerMinute", 10))
			);

			// The forwarding probe mails an address nobody has verified.
			options.AddPolicy(
				ConnectedMailboxEndpoints.ProbeRateLimitPolicy,
				PerCaller(limits.GetValue("MailboxProbePerMinute", 5))
			);

			// Password guessing and sign-up or verification-mail floods.
			options.AddPolicy(
				AuthEndpoints.RateLimitPolicy,
				PerCaller(limits.GetValue("AuthPerMinute", 10))
			);

			// Each OAuth start writes a row, anonymously.
			options.AddPolicy(
				ExternalAuthEndpoints.RateLimitPolicy,
				PerCaller(limits.GetValue("OAuthPerMinute", 20))
			);

			// The relay's body is held whole until its signature is checked,
			// so how many are held at once is what bounds the memory a caller
			// without the secret can claim. Queued rather than refused: a
			// refusal sends the message to the Worker's fallback address.
			options.AddConcurrencyLimiter(
				InboundEmailEndpoints.ConcurrencyPolicy,
				limiter =>
				{
					limiter.PermitLimit = limits.GetValue("InboundConcurrency", 8);
					limiter.QueueLimit = 64;
					limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
				}
			);
		});

		return services;
	}

	/// <summary>
	/// Forwarded headers are read only when trusted proxies are configured.
	/// With none, the middleware would trust every peer — anyone could claim
	/// any address — so it is left out and the socket address is used as is.
	/// </summary>
	public static WebApplication UseStoCashEdge(this WebApplication app)
	{
		if (TrustedNetworks(app.Configuration).Count > 0)
		{
			app.UseForwardedHeaders();
		}

		app.UseRateLimiter();
		return app;
	}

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
