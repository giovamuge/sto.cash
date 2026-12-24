using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;
using StoCash.Application.Webhooks;

namespace StoCash.Application.Tests;

/// <summary>
/// The guard at the moment of connecting. A name can answer with a public
/// address when the policy asks and a private one when the request is made, so
/// the connection itself is refused, whatever was said before.
/// </summary>
public class CallbackConnectionTests
{
	[Fact]
	public async Task Cloud_NeverOpensAConnectionToAPrivateAddress()
	{
		using var listener = Listen();
		using var client = Client(DeploymentMode.Cloud);

		await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(Url(listener)));

		Assert.False(listener.Pending());
	}

	[Fact]
	public async Task SelfHosted_ReachesTheOperatorsOwnMachine()
	{
		using var listener = Listen();
		using var client = Client(DeploymentMode.SelfHosted);

		var answering = AnswerAsync(listener);
		using var response = await client.GetAsync(Url(listener));
		await answering;

		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
	}

	private static HttpClient Client(DeploymentMode mode)
	{
		var policy = new CallbackUrlPolicy(Options.Create(new DeploymentOptions { Mode = mode }));
		return new HttpClient(
			new SocketsHttpHandler { UseProxy = false, ConnectCallback = policy.ConnectAsync }
		)
		{
			Timeout = TimeSpan.FromSeconds(5),
		};
	}

	private static TcpListener Listen()
	{
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		return listener;
	}

	private static string Url(TcpListener listener) =>
		$"http://localhost:{((IPEndPoint)listener.LocalEndpoint).Port}/hook";

	private static async Task AnswerAsync(TcpListener listener)
	{
		using var connection = await listener.AcceptTcpClientAsync();
		var stream = connection.GetStream();
		_ = await stream.ReadAsync(new byte[1024]);
		await stream.WriteAsync("HTTP/1.1 204 No Content\r\n\r\n"u8.ToArray());
	}
}
