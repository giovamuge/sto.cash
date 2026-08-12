using System.Net;
using System.Net.Http.Headers;

namespace StoCash.Identity.Tests;

/// <summary>
/// Answers requests from a fixed routing table, so an adapter can be driven
/// end to end without reaching the real provider. Requests that match nothing
/// come back as 404 rather than throwing, which is also what a provider does
/// when we ask for the wrong thing.
/// </summary>
internal sealed class StubHttpMessageHandler(
	IReadOnlyDictionary<string, (HttpStatusCode Status, string Body)> routes
) : HttpMessageHandler
{
	internal List<HttpRequestMessage> Requests { get; } = [];

	protected override Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken
	)
	{
		Requests.Add(request);

		var key = request.RequestUri!.GetLeftPart(UriPartial.Path);
		if (!routes.TryGetValue(key, out var route))
		{
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
		}

		var response = new HttpResponseMessage(route.Status)
		{
			Content = new StringContent(route.Body),
		};
		response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

		return Task.FromResult(response);
	}
}
