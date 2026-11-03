using System.Net.Http.Json;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// A bank sender behind an account's detection, and the notification formats
/// that teach the parser its wording.
/// </summary>
public sealed partial class StoCashApiClient
{
	public async Task<NotificationSourceResponse> GetSourceAsync(
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				$"/notification-sources/{id}",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.NotificationSourceResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<IReadOnlyList<ExtractionTemplateResponse>> ListTemplatesAsync(
		Guid sourceId,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				$"/notification-sources/{sourceId}/templates",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.IReadOnlyListExtractionTemplateResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<ExtractionTemplateResponse> CreateTemplateAsync(
		Guid sourceId,
		string name,
		string bodyText,
		CancellationToken cancellationToken = default
	)
	{
		var payload = JsonContent.Create(
			new CreateExtractionTemplateRequest(name, bodyText),
			StoCashJsonContext.Default.CreateExtractionTemplateRequest
		);

		var response = await SendAsync(
				HttpMethod.Post,
				$"/notification-sources/{sourceId}/templates",
				payload,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.ExtractionTemplateResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task DeleteTemplateAsync(
		Guid sourceId,
		Guid templateId,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Delete,
				$"/notification-sources/{sourceId}/templates/{templateId}",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		response.Dispose();
	}
}
