using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Email.DependencyInjection;
using StoCash.Email.Resend;
using StoCash.Email.Smtp;

namespace StoCash.Email.Tests;

/// <summary>
/// Outbound mail through Resend: the request it sends, a refusal surfacing as
/// a failure the best-effort callers log, and configuration choosing the one
/// sender.
/// </summary>
public sealed class ResendEmailSenderTests
{
	[Fact]
	public async Task Posts_the_message_with_the_key_as_bearer()
	{
		var handler = new RecordingHandler(HttpStatusCode.OK, """{"id":"abc"}""");
		var sender = Create(handler);

		await sender.SendAsync(new OutgoingEmailMessage("payer@example.com", "Oggetto", "Corpo"));

		Assert.Equal(HttpMethod.Post, handler.Method);
		Assert.Equal("https://api.resend.com/emails", handler.Url);
		Assert.Equal("Bearer re_test", handler.Authorization);
		using var body = JsonDocument.Parse(handler.Body);
		var root = body.RootElement;
		Assert.Equal("sto.cash <noreply@sto.cash>", root.GetProperty("from").GetString());
		Assert.Equal("payer@example.com", root.GetProperty("to")[0].GetString());
		Assert.Equal("Oggetto", root.GetProperty("subject").GetString());
		Assert.Equal("Corpo", root.GetProperty("text").GetString());
	}

	[Fact]
	public async Task A_refusal_throws_with_resends_reason()
	{
		var handler = new RecordingHandler(
			HttpStatusCode.Forbidden,
			"""{"statusCode":403,"name":"validation_error","message":"The domain is not verified."}"""
		);

		var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
			Create(handler).SendAsync(new OutgoingEmailMessage("a@example.com", "s", "b"))
		);

		Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
		Assert.Contains("The domain is not verified.", error.Message);
		Assert.DoesNotContain("re_test", error.Message);
	}

	[Theory]
	[InlineData("true", typeof(ResendEmailSender))]
	[InlineData("false", typeof(SmtpEmailSender))]
	public void Configuration_chooses_the_sender(string resendEnabled, Type expected)
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(
				new Dictionary<string, string?>
				{
					["Email:Resend:Enabled"] = resendEnabled,
					["Email:Resend:ApiKey"] = "re_test",
					["Email:Resend:FromAddress"] = "noreply@sto.cash",
				}
			)
			.Build();
		var services = new ServiceCollection().AddLogging().AddStoCashEmail(configuration);
		using var provider = services.BuildServiceProvider();
		using var scope = provider.CreateScope();

		Assert.IsType(expected, scope.ServiceProvider.GetRequiredService<IEmailSender>());
	}

	private static ResendEmailSender Create(HttpMessageHandler handler) =>
		new(
			new HttpClient(handler),
			Options.Create(
				new ResendSenderOptions
				{
					Enabled = true,
					ApiKey = "re_test",
					FromAddress = "sto.cash <noreply@sto.cash>",
				}
			)
		);

	private sealed class RecordingHandler(HttpStatusCode status, string response)
		: HttpMessageHandler
	{
		public HttpMethod? Method { get; private set; }

		public string? Url { get; private set; }

		public string? Authorization { get; private set; }

		public string Body { get; private set; } = "";

		protected override async Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken
		)
		{
			Method = request.Method;
			Url = request.RequestUri!.ToString();
			Authorization = request.Headers.Authorization?.ToString();
			Body = await request.Content!.ReadAsStringAsync(cancellationToken);
			return new HttpResponseMessage(status)
			{
				Content = new StringContent(response, Encoding.UTF8, "application/json"),
			};
		}
	}
}
