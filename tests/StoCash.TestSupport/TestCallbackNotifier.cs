using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Webhooks;

namespace StoCash.TestSupport;

/// <summary>
/// A <see cref="PaymentCallbackNotifier"/> wired to a handler that never
/// touches the network, plus a record of what it was asked to call.
///
/// Most reconciliation tests create payments with no callback URL, so the
/// notifier short-circuits before any request — they only need it to exist.
/// The recorded requests matter to the tests that do register one.
/// </summary>
public sealed class TestCallbackNotifier
{
	private readonly RecordingHandler _handler;

	public PaymentCallbackNotifier Notifier { get; }

	public IReadOnlyList<HttpRequestMessage> Requests => _handler.Requests;

	public TestCallbackNotifier(
		HttpStatusCode status = HttpStatusCode.OK,
		DeploymentMode mode = DeploymentMode.SelfHosted
	)
	{
		_handler = new RecordingHandler(status);

		Notifier = new PaymentCallbackNotifier(
			new HttpClient(_handler),
			new CallbackUrlPolicy(Options.Create(new DeploymentOptions { Mode = mode })),
			NullLogger<PaymentCallbackNotifier>.Instance
		);
	}

	/// <summary>Convenience for the many tests that never register a callback.</summary>
	public static PaymentCallbackNotifier Unused() => new TestCallbackNotifier().Notifier;

	private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
	{
		internal List<HttpRequestMessage> Requests { get; } = [];

		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken
		)
		{
			Requests.Add(request);
			return Task.FromResult(new HttpResponseMessage(status));
		}
	}
}
