using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using StoCash.Application.Banking;

namespace StoCash.Banking.EnableBanking;

/// <summary>Reading transactions, and the one way every request is sent.</summary>
internal sealed partial class EnableBankingClient
{
	/// <summary>A runaway pager stops here; fine's bound.</summary>
	private const int MaxPages = 200;

	public async Task<BankRead> ReadCreditsAsync(
		string accountUid,
		DateOnly from,
		CancellationToken cancellationToken = default
	)
	{
		var path =
			$"accounts/{Uri.EscapeDataString(accountUid)}/transactions?date_from={from:yyyy-MM-dd}";
		var credits = new List<BankCredit>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		string? key = null;

		for (var page = 0; page < MaxPages; page++)
		{
			var url = key is null ? path : $"{path}&continuation_key={Uri.EscapeDataString(key)}";
			TransactionPage result;
			try
			{
				result = await SendAsync(
					HttpMethod.Get,
					url,
					null,
					EnableBankingJsonContext.Default.TransactionPage,
					cancellationToken
				);
			}
			catch (EnableBankingException ex) when (ex.ConsentEnded)
			{
				return BankRead.Ended;
			}

			foreach (var transaction in result.Transactions ?? [])
			{
				if (CreditReader.Read(transaction) is { } credit)
				{
					credits.Add(credit);
				}
			}

			if (string.IsNullOrEmpty(result.ContinuationKey) || !seen.Add(result.ContinuationKey))
			{
				break;
			}

			key = result.ContinuationKey;
		}

		return new BankRead(credits, false);
	}

	private async Task<T> SendAsync<T>(
		HttpMethod method,
		string path,
		HttpContent? content,
		JsonTypeInfo<T> type,
		CancellationToken cancellationToken
	)
	{
		using var request = Request(method, path, content);
		try
		{
			using var response = await http.SendAsync(request, cancellationToken);
			if (!response.IsSuccessStatusCode)
			{
				var body = await response.Content.ReadAsStringAsync(cancellationToken);
				throw new EnableBankingException(
					response.StatusCode,
					body.Length > 500 ? body[..500] : body
				);
			}

			await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
			return await JsonSerializer.DeserializeAsync(stream, type, cancellationToken)
				?? throw new HttpRequestException("Enable Banking answered with nothing.");
		}
		catch (JsonException ex)
		{
			throw new HttpRequestException("Enable Banking's answer did not parse.", ex);
		}
		catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
		{
			throw new HttpRequestException("Enable Banking did not answer in time.", ex);
		}
	}

	private HttpRequestMessage Request(HttpMethod method, string path, HttpContent? content)
	{
		var request = new HttpRequestMessage(method, path) { Content = content };
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", signer.Token());
		request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
		return request;
	}
}

/// <summary>Enable Banking, or the bank behind it, refused the request.</summary>
internal sealed class EnableBankingException(HttpStatusCode status, string body)
	: HttpRequestException($"Enable Banking {(int)status}", null, status)
{
	public HttpStatusCode Status => status;

	/// <summary>
	/// The session is over: expired, revoked or closed at the bank. Not an
	/// inactive application, which is the operator's to fix and must not
	/// disconnect every owner's account.
	/// </summary>
	public bool ConsentEnded =>
		status
			is HttpStatusCode.Unauthorized
				or HttpStatusCode.Forbidden
				or HttpStatusCode.Gone
				or HttpStatusCode.UnprocessableEntity
		&& body.Contains("session", StringComparison.OrdinalIgnoreCase)
		&& !body.Contains("not active", StringComparison.OrdinalIgnoreCase);
}
