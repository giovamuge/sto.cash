using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Email.Configuration;

namespace StoCash.Email.Resend;

/// <summary>
/// Outbound mail through Resend's HTTP API (<c>POST /emails</c>), for hosts
/// where SMTP is blocked or a sending domain is managed at Resend. Same
/// contract as SmtpEmailSender: a failure throws, and the callers, which treat
/// delivery as best-effort, log it.
/// </summary>
public sealed class ResendEmailSender(HttpClient httpClient, IOptions<ResendSenderOptions> options)
	: IEmailSender
{
	public async Task SendAsync(
		OutgoingEmailMessage message,
		CancellationToken cancellationToken = default
	)
	{
		var settings = options.Value;
		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			new Uri(settings.BaseAddress, "emails")
		)
		{
			Content = JsonContent.Create(
				new ResendEmailRequest(
					settings.FromAddress,
					[message.To],
					message.Subject,
					message.Body
				),
				ResendJsonContext.Default.ResendEmailRequest
			),
		};
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);

		using var response = await httpClient.SendAsync(request, cancellationToken);
		if (response.IsSuccessStatusCode)
		{
			return;
		}

		// Resend explains a refusal (unverified domain, invalid key) in the
		// body; the request itself, and so the key, is never part of the error.
		var error = await ReadErrorAsync(response, cancellationToken);
		throw new HttpRequestException(
			$"Resend refused the message: {(int)response.StatusCode} {error?.Name} {error?.Message}".TrimEnd(),
			inner: null,
			response.StatusCode
		);
	}

	private static async Task<ResendError?> ReadErrorAsync(
		HttpResponseMessage response,
		CancellationToken cancellationToken
	)
	{
		try
		{
			return await response.Content.ReadFromJsonAsync(
				ResendJsonContext.Default.ResendError,
				cancellationToken
			);
		}
		catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
		{
			return null;
		}
	}
}
