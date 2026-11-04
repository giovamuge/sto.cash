using System.Buffers.Text;
using System.Net;
using System.Text;

namespace StoCash.Email.Tests;

/// <summary>The Gmail API's two endpoints, answering from a list of messages.</summary>
internal sealed class ScriptedGmail : HttpMessageHandler
{
	private readonly Dictionary<string, (DateTimeOffset At, string? Subject)> _messages = [];

	public string LastQuery { get; private set; } = string.Empty;

	public int Requests { get; private set; }

	public void Add(string id, DateTimeOffset at, string? body) => _messages[id] = (at, body);

	protected override Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken
	)
	{
		Requests++;
		var url = request.RequestUri!;
		if (url.AbsolutePath.EndsWith("/messages", StringComparison.Ordinal))
		{
			LastQuery = Uri.UnescapeDataString(url.Query);
			var ids = string.Join(",", _messages.Keys.Select(id => $$"""{"id":"{{id}}"}"""));
			return Json($$"""{"messages":[{{ids}}]}""");
		}

		var (at, subject) = _messages[url.Segments[^1]];
		if (subject is null)
		{
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
		}

		var mime =
			"From: notifiche@finecobank.com\r\nSubject: "
			+ subject
			+ "\r\nContent-Type: text/plain\r\n\r\nImporto: 10,00 EUR\r\n";
		var raw = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(mime));
		return Json($$"""{"raw":"{{raw}}","internalDate":"{{at.ToUnixTimeMilliseconds()}}"}""");
	}

	private static Task<HttpResponseMessage> Json(string body) =>
		Task.FromResult(
			new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(body, Encoding.UTF8, "application/json"),
			}
		);
}
