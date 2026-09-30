using System.Net.Http.Json;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// The only place the app talks to StoCash.
///
/// Every call goes through the source-generated serialiser: the reflection one
/// is RequiresUnreferencedCode, so on a trimmed or AOT-published build it is
/// not a warning to weigh but a failure at the first response.
///
/// Transport failure and rejection are kept apart, for the same reason the web
/// client keeps them apart: a refused connection is not an expired session,
/// and signing someone out because the API restarted would be worse than the
/// outage.
/// </summary>
public sealed partial class StoCashApiClient(HttpClient http, ISessionStore session)
{
	public async Task<SignInResponse> SignInAsync(
		string email,
		string password,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				"/auth/sign-in",
				JsonContent.Create(
					new SignInRequest(email, password),
					StoCashJsonContext.Default.SignInRequest
				),
				authenticated: false,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.SignInResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<PaymentResponse> CreatePaymentAsync(
		CreatePaymentRequest request,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				"/payments",
				JsonContent.Create(request, StoCashJsonContext.Default.CreatePaymentRequest),
				authenticated: true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.PaymentResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	private async Task<HttpResponseMessage> SendAsync(
		HttpMethod method,
		string path,
		HttpContent? content,
		bool authenticated,
		CancellationToken cancellationToken
	)
	{
		using var request = new HttpRequestMessage(method, path) { Content = content };

		if (authenticated && await session.ReadTokenAsync().ConfigureAwait(false) is { } token)
		{
			request.Headers.Authorization = new("Bearer", token);
		}

		try
		{
			return await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
		}
		catch (HttpRequestException cause)
		{
			throw new ApiUnavailableException(path, cause);
		}
	}

	private static async Task<T> ReadAsync<T>(
		HttpResponseMessage response,
		System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo,
		CancellationToken cancellationToken
	)
	{
		using (response)
		{
			if (!response.IsSuccessStatusCode)
			{
				throw new ApiException(response.StatusCode);
			}

			return await response
					.Content.ReadFromJsonAsync(typeInfo, cancellationToken)
					.ConfigureAwait(false)
				?? throw new ApiException(response.StatusCode);
		}
	}
}
