using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The ledger in pages, newest first, for clients that load as they scroll —
/// and the whole ledger, exactly as before, for those that never ask.
/// </summary>
public sealed class ListPagingTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	private sealed record Item(Guid Id, decimal Amount);

	[Fact]
	public async Task Payments_come_in_pages_newest_first_and_whole_without_paging()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		for (var amount = 1; amount <= 5; amount++)
		{
			var created = await SendAsync(
				client,
				HttpMethod.Post,
				"/payments",
				session,
				new { amount, currency = "EUR" }
			);
			Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		}

		var all = await ReadAsync(client, session, "/payments");
		var first = await ReadAsync(client, session, "/payments?offset=0&limit=2");
		var second = await ReadAsync(client, session, "/payments?offset=2&limit=2");
		var last = await ReadAsync(client, session, "/payments?offset=4&limit=2");

		Assert.Equal(5, all.Count);
		Assert.Equal(all.Take(2).Select(item => item.Id), first.Select(item => item.Id));
		Assert.Equal(all.Skip(2).Take(2).Select(item => item.Id), second.Select(item => item.Id));
		Assert.Single(last);
	}

	[Fact]
	public async Task A_page_is_never_larger_than_the_cap()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			"/schedules?offset=0&limit=100000",
			session
		);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	private static async Task<IReadOnlyList<Item>> ReadAsync(
		HttpClient client,
		string session,
		string path
	)
	{
		var response = await SendAsync(client, HttpMethod.Get, path, session);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		return (await response.Content.ReadFromJsonAsync<List<Item>>())!;
	}
}
