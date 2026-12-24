using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Webhooks;
using StoCash.Domain.Webhooks;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.TestSupport;

/// <summary>
/// A <see cref="PaymentCallbackNotifier"/> wired to a handler that never
/// touches the network, plus a record of what it was asked to call.
///
/// Most reconciliation tests create payments with no callback URL, so the
/// notifier short-circuits before any request — they only need it to exist.
/// The recorded requests matter to the tests that do register one.
///
/// Those are also the only ones that need <paramref name="connections"/>: the
/// signing key is read from the account, and that read only happens once a
/// delivery is actually going out. A test with no callback URL never reaches
/// it, which is why the default is a factory pointing at nothing.
/// </summary>
public sealed class TestCallbackNotifier
{
	private readonly RecordingHandler _handler;

	public PaymentCallbackNotifier Notifier { get; }

	public IReadOnlyList<HttpRequestMessage> Requests => _handler.Requests;

	/// <summary>Each request's body, read as it went out (the content is disposed after).</summary>
	public IReadOnlyList<string> Bodies => _handler.Bodies;

	/// <summary>The last delivery's body, the material its signature covers.</summary>
	public string? LastBody => _handler.Bodies.LastOrDefault();

	/// <summary>What the destination answers from now on.</summary>
	public HttpStatusCode Status
	{
		get => _handler.Status;
		set => _handler.Status = value;
	}

	public TestCallbackNotifier(
		HttpStatusCode status = HttpStatusCode.OK,
		DeploymentMode mode = DeploymentMode.SelfHosted,
		SqliteConnectionFactory? connections = null,
		TimeProvider? timeProvider = null,
		Action<HttpRequestMessage>? onRequest = null
	)
	{
		_handler = new RecordingHandler(status, onRequest);

		Notifier = new PaymentCallbackNotifier(
			new HttpClient(_handler),
			new CallbackUrlPolicy(Options.Create(new DeploymentOptions { Mode = mode })),
			new WebhookSecretService(
				new UserStore(connections ?? new SqliteConnectionFactory("Data Source=:memory:")),
				timeProvider ?? TimeProvider.System
			),
			timeProvider ?? TimeProvider.System,
			NullLogger<PaymentCallbackNotifier>.Instance
		);
	}

	/// <summary>
	/// The signature header the last delivery carried, or null if it went out
	/// unsigned.
	/// </summary>
	public string? LastSignature =>
		_handler.Requests.LastOrDefault() is { } request
		&& request.Headers.TryGetValues(WebhookSignature.HeaderName, out var values)
			? values.FirstOrDefault()
			: null;

	/// <summary>Convenience for the many tests that never register a callback.</summary>
	public static PaymentCallbackNotifier Unused() => new TestCallbackNotifier().Notifier;

	private sealed class RecordingHandler(
		HttpStatusCode status,
		Action<HttpRequestMessage>? onRequest
	) : HttpMessageHandler
	{
		internal List<HttpRequestMessage> Requests { get; } = [];

		internal List<string> Bodies { get; } = [];

		internal HttpStatusCode Status { get; set; } = status;

		protected override async Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken
		)
		{
			Requests.Add(request);
			Bodies.Add(
				request.Content is null
					? ""
					: await request.Content.ReadAsStringAsync(cancellationToken)
			);
			onRequest?.Invoke(request);
			return new HttpResponseMessage(Status);
		}
	}
}
