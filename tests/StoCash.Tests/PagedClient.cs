using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>Reading the paged lists the way a client does: a page, then the cursor it was given.</summary>
internal static class PagedClient
{
	internal const string NextCursor = "X-Next-Cursor";

	internal sealed record Item(Guid Id);

	internal static async Task<List<string>> CreatePaymentsAsync(
		HttpClient client,
		string session,
		int count
	)
	{
		var tokens = new List<string>();
		for (var amount = 1; amount <= count; amount++)
		{
			var created = await SendAsync(
				client,
				HttpMethod.Post,
				"/payments",
				session,
				new { amount, currency = "EUR" }
			);
			Assert.Equal(HttpStatusCode.Created, created.StatusCode);
			tokens.Add((await created.Content.ReadFromJsonAsync<Created>())!.Token);
		}

		return tokens;
	}

	internal static async Task<Guid> IdOfAsync(HttpClient client, string session) =>
		(await GetAsync(client, session, "/payments")).Items[0].Id;

	internal sealed record Created(string Token);

	internal sealed record Page(HttpResponseMessage Response, List<Item> Items, string? Next);

	internal static async Task<Page> GetAsync(HttpClient client, string session, string path)
	{
		var response = await SendAsync(client, HttpMethod.Get, path, session);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		var next = response.Headers.TryGetValues(NextCursor, out var values)
			? values.Single()
			: null;
		return new Page(response, (await response.Content.ReadFromJsonAsync<List<Item>>())!, next);
	}

	/// <summary>Every row of a list, page by page, in the order they came.</summary>
	internal static async Task<List<Item>> WalkAsync(
		HttpClient client,
		string session,
		string path,
		int limit
	)
	{
		var all = new List<Item>();
		string? cursor = null;
		var separator = path.Contains('?') ? '&' : '?';
		for (var pages = 0; pages < 20; pages++)
		{
			var page = await GetAsync(
				client,
				session,
				$"{path}{separator}limit={limit}" + (cursor is null ? "" : $"&cursor={cursor}")
			);
			Assert.True(page.Items.Count <= limit);
			all.AddRange(page.Items);
			if (page.Next is null)
			{
				return all;
			}

			cursor = page.Next;
		}

		throw new InvalidOperationException("The cursor never ran out.");
	}
}
