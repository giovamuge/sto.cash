using System.Buffers.Text;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace StoCash.Email.Gmail;

/// <summary>
/// The two Gmail API calls a direct connection needs, over plain HTTP: search
/// the owner's mailbox with a query Google evaluates, and fetch one match as
/// raw MIME. Nothing is modified — the grant is read-only, so it could not be.
/// </summary>
public sealed class GmailApiClient(HttpClient httpClient)
{
	private const string Messages = "https://gmail.googleapis.com/gmail/v1/users/me/messages";

	/// <summary>A run reads at most this many matches; the rest wait for the next one.</summary>
	public const int MaxMessagesPerRun = 200;

	/// <summary>
	/// How far the listing goes before giving up. Ids are cheap; this only
	/// bounds an inbox that matched absurdly much since its boundary.
	/// </summary>
	private const int MaxListedPages = 50;

	/// <summary>
	/// The oldest <see cref="MaxMessagesPerRun"/> matches. Gmail lists newest
	/// first, so the whole listing is read and its tail kept: keeping the head
	/// would move the boundary to the newest match and skip every older one
	/// for good. The next run starts after the newest of these.
	/// </summary>
	public async Task<IReadOnlyList<string>> SearchAsync(
		string accessToken,
		string query,
		CancellationToken cancellationToken
	)
	{
		var ids = new List<string>();
		string? page = null;
		var pages = 0;

		do
		{
			var url =
				$"{Messages}?maxResults=500&q={Uri.EscapeDataString(query)}"
				+ (page is null ? "" : $"&pageToken={Uri.EscapeDataString(page)}");

			var list = await GetAsync(
				url,
				accessToken,
				GmailJsonContext.Default.GmailMessageList,
				cancellationToken
			);
			foreach (var message in list?.Messages ?? [])
			{
				if (message.Id is { Length: > 0 } id)
				{
					ids.Add(id);
				}
			}

			page = list?.NextPageToken;
		} while (page is not null && ++pages < MaxListedPages);

		return ids.Count > MaxMessagesPerRun ? ids[^MaxMessagesPerRun..] : ids;
	}

	/// <returns>The message bytes and Google's receive time, or null when it cannot be read.</returns>
	public async Task<(byte[] Raw, long InternalDate)?> GetRawAsync(
		string accessToken,
		string id,
		CancellationToken cancellationToken
	)
	{
		var message = await GetAsync(
			$"{Messages}/{Uri.EscapeDataString(id)}?format=raw",
			accessToken,
			GmailJsonContext.Default.GmailRawMessage,
			cancellationToken
		);

		if (
			message?.Raw is not { Length: > 0 } raw
			|| !long.TryParse(
				message.InternalDate,
				NumberStyles.None,
				CultureInfo.InvariantCulture,
				out var internalDate
			)
		)
		{
			return null;
		}

		return (Base64Url.DecodeFromChars(raw), internalDate);
	}

	private async Task<T?> GetAsync<T>(
		string url,
		string accessToken,
		System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type,
		CancellationToken cancellationToken
	)
	{
		using var request = new HttpRequestMessage(HttpMethod.Get, url);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

		using var response = await httpClient.SendAsync(request, cancellationToken);
		response.EnsureSuccessStatusCode();
		return await response.Content.ReadFromJsonAsync(type, cancellationToken);
	}
}
