using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client;

/// <summary>
/// The four shapes every call takes — read, write with a body, write without
/// one, write for no answer — so an endpoint is one line naming its route and
/// its types, and the transport rules live in one place.
/// </summary>
public sealed partial class StoCashApiClient
{
	private async Task<T> GetAsync<T>(
		string path,
		JsonTypeInfo<T> response,
		CancellationToken cancellationToken
	)
	{
		var message = await SendAsync(HttpMethod.Get, path, null, true, cancellationToken)
			.ConfigureAwait(false);
		return await ReadAsync(message, response, cancellationToken).ConfigureAwait(false);
	}

	/// <summary>
	/// A list the API pages by keyset: the body is the array, and the cursor
	/// for the following page travels in <c>X-Next-Cursor</c>.
	/// </summary>
	private async Task<Page<T>> GetPageAsync<T>(
		string path,
		JsonTypeInfo<IReadOnlyList<T>> response,
		CancellationToken cancellationToken
	)
	{
		using var message = await SendAsync(HttpMethod.Get, path, null, true, cancellationToken)
			.ConfigureAwait(false);
		var next = message.Headers.TryGetValues("X-Next-Cursor", out var values)
			? values.FirstOrDefault()
			: null;
		var items = await ReadAsync(message, response, cancellationToken).ConfigureAwait(false);
		return new Page<T>(items, next);
	}

	private async Task<TResponse> WriteAsync<TRequest, TResponse>(
		HttpMethod method,
		string path,
		TRequest body,
		JsonTypeInfo<TRequest> request,
		JsonTypeInfo<TResponse> response,
		CancellationToken cancellationToken
	)
	{
		var message = await SendAsync(
				method,
				path,
				JsonContent.Create(body, request),
				true,
				cancellationToken
			)
			.ConfigureAwait(false);
		return await ReadAsync(message, response, cancellationToken).ConfigureAwait(false);
	}

	/// <summary>A command the API answers with the resource it changed.</summary>
	private async Task<TResponse> PostAsync<TResponse>(
		string path,
		JsonTypeInfo<TResponse> response,
		CancellationToken cancellationToken
	)
	{
		var message = await SendAsync(HttpMethod.Post, path, null, true, cancellationToken)
			.ConfigureAwait(false);
		return await ReadAsync(message, response, cancellationToken).ConfigureAwait(false);
	}

	/// <summary>A command answered with 204 — or refused.</summary>
	private async Task CommandAsync(
		HttpMethod method,
		string path,
		HttpContent? content,
		CancellationToken cancellationToken
	)
	{
		using var message = await SendAsync(method, path, content, true, cancellationToken)
			.ConfigureAwait(false);
		await EnsureSuccessAsync(message, cancellationToken).ConfigureAwait(false);
	}

	/// <summary>
	/// Reads the problem document (<c>application/problem+json</c>) of a
	/// refusal: its <c>code</c> and <c>detail</c>. Anything else — a proxy's
	/// HTML page, an empty body — is simply no reason, never a crash.
	/// </summary>
	private static async Task EnsureSuccessAsync(
		HttpResponseMessage response,
		CancellationToken cancellationToken
	)
	{
		if (response.IsSuccessStatusCode)
		{
			return;
		}

		string? code = null;
		string? detail = null;
		try
		{
			var text = await response
				.Content.ReadAsStringAsync(cancellationToken)
				.ConfigureAwait(false);
			if (text.Length is > 0 and < 4096)
			{
				using var document = JsonDocument.Parse(text);
				if (document.RootElement.ValueKind == JsonValueKind.Object)
				{
					code = StringMember(document.RootElement, "code");
					detail = StringMember(document.RootElement, "detail");
				}
			}
		}
		catch (JsonException)
		{
			// Not JSON: no reason to report.
		}

		throw new ApiException(response.StatusCode, code, detail);
	}

	private static string? StringMember(JsonElement element, string name) =>
		element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
			? value.GetString()
			: null;
}
