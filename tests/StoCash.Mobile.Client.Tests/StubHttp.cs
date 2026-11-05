using System.Net;
using System.Text;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// Answers with a canned response, or throws the way a dead network does.
/// </summary>
internal sealed class StubHttp(
	HttpStatusCode status,
	string body = "",
	params (string Name, string Value)[] headers
) : HttpMessageHandler
{
	private readonly Exception? _failure;

	internal StubHttp(Exception failure)
		: this(HttpStatusCode.OK) => _failure = failure;

	internal HttpRequestMessage? LastRequest { get; private set; }

	internal string? LastBody { get; private set; }

	protected override async Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken
	)
	{
		LastRequest = request;
		LastBody = request.Content is null
			? null
			: await request.Content.ReadAsStringAsync(cancellationToken);

		if (_failure is not null)
		{
			throw _failure;
		}

		var response = new HttpResponseMessage(status)
		{
			Content = new StringContent(body, Encoding.UTF8, "application/json"),
		};
		foreach (var (name, value) in headers)
		{
			response.Headers.Add(name, value);
		}

		return response;
	}

	internal static StoCashApiClient Client(HttpMessageHandler handler, string? token = null) =>
		new(
			new HttpClient(handler) { BaseAddress = new Uri("http://api.example") },
			new StubSession(token)
		);

	private sealed class StubSession(string? token) : ISessionStore
	{
		public ValueTask<string?> ReadTokenAsync() => new(token);

		public ValueTask WriteTokenAsync(string value) => ValueTask.CompletedTask;

		public ValueTask ClearAsync() => ValueTask.CompletedTask;
	}
}
