using Microsoft.Extensions.Options;
using StoCash.Application.Webhooks;

namespace StoCash.Application.Tests;

/// <summary>
/// The SSRF guard. StoCash sits inside a network an outside attacker cannot
/// reach; letting a customer choose the callback destination lends them that
/// position, so in Cloud mode private destinations are refused.
/// </summary>
public class CallbackUrlPolicyTests
{
	private static CallbackUrlPolicy Policy(DeploymentMode mode) =>
		new(Options.Create(new DeploymentOptions { Mode = mode }));

	[Theory]
	// The cloud metadata endpoint — hands out IAM credentials on AWS and GCP.
	[InlineData("http://169.254.169.254/latest/meta-data/")]
	[InlineData("http://127.0.0.1:8080/admin")]
	[InlineData("http://localhost/admin")]
	[InlineData("http://10.0.0.5/internal")]
	[InlineData("http://172.17.0.1/")] // the Docker host from a container
	[InlineData("http://192.168.1.1/")]
	[InlineData("http://[::1]/")]
	[InlineData("http://0.0.0.1/")]
	[InlineData("http://100.100.100.200/")] // another cloud's metadata endpoint
	[InlineData("http://224.0.0.1/")]
	[InlineData("http://[::ffff:10.0.0.5]/")]
	[InlineData("http://[fd00:ec2::254]/")]
	[InlineData("http://[64:ff9b::a9fe:a9fe]/")] // 169.254.169.254 written in IPv6
	[InlineData("http://[2002:a9fe:a9fe::1]/")]
	public async Task Cloud_RefusesPrivateDestinations(string url)
	{
		Assert.False(await Policy(DeploymentMode.Cloud).IsAllowedAsync(url));
	}

	[Theory]
	[InlineData("https://example.com/hook")]
	[InlineData("https://8.8.8.8/hook")]
	[InlineData("https://[2606:4700:4700::1111]/hook")]
	public async Task Cloud_AllowsPublicDestinations(string url)
	{
		Assert.True(await Policy(DeploymentMode.Cloud).IsAllowedAsync(url));
	}

	/// <summary>
	/// A hostname that resolves to a private address is the straightforward way
	/// around a check that only looks at literal IPs.
	/// </summary>
	[Fact]
	public async Task Cloud_RefusesAHostnameThatResolvesToAPrivateAddress()
	{
		Assert.False(await Policy(DeploymentMode.Cloud).IsAllowedAsync("http://localhost/hook"));
	}

	[Fact]
	public async Task Cloud_RefusesAHostThatCannotBeResolved()
	{
		var allowed = await Policy(DeploymentMode.Cloud)
			.IsAllowedAsync("https://this-host-does-not-exist.invalid/hook");

		Assert.False(allowed);
	}

	/// <summary>
	/// Self-hosting means the operator registers their own URLs against their
	/// own machine. Blocking loopback there would break the ordinary case for
	/// no gain — they would only be attacking themselves.
	/// </summary>
	[Theory]
	[InlineData("http://127.0.0.1:3000/paid")]
	[InlineData("http://192.168.1.50/paid")]
	[InlineData("https://example.com/paid")]
	public async Task SelfHosted_AllowsAnyDestination(string url)
	{
		Assert.True(await Policy(DeploymentMode.SelfHosted).IsAllowedAsync(url));
	}

	[Fact]
	public async Task AMalformedUrlIsNeverAllowed()
	{
		Assert.False(await Policy(DeploymentMode.SelfHosted).IsAllowedAsync("not-a-url"));
	}
}
