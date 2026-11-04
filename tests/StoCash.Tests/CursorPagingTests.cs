using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;
using static StoCash.Tests.PagedClient;

namespace StoCash.Tests;

/// <summary>
/// Long lists in pages by cursor, end to end: the body stays a plain array,
/// the next page's cursor travels in X-Next-Cursor, and a list asked for with
/// no paging is whole, as it always was.
/// </summary>
public sealed class CursorPagingTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Following_the_cursor_walks_the_payments_once_each_and_the_last_page_has_none()
	{
		var (client, session) = await SignedInAsync();
		await CreatePaymentsAsync(client, session, 5);

		var whole = await GetAsync(client, session, "/payments");
		var walked = await WalkAsync(client, session, "/payments", limit: 2);

		Assert.False(whole.Response.Headers.Contains(NextCursor));
		Assert.Equal(5, whole.Items.Count);
		Assert.Equal(whole.Items, walked);
	}

	[Fact]
	public async Task A_payments_activity_pages_the_same_way_and_stays_the_owners()
	{
		var (client, session) = await SignedInAsync();
		var payment = (await CreatePaymentsAsync(client, session, 1))[0];
		for (var i = 0; i < 5; i++)
		{
			await client.PostAsJsonAsync($"/pay/{payment}/events", new { kind = "Opened" });
		}

		var path = $"/payments/{await IdOfAsync(client, session)}/activity";
		var whole = await GetAsync(client, session, path);
		var walked = await WalkAsync(client, session, path, limit: 2);

		Assert.Equal(5, whole.Items.Count);
		Assert.Equal(whole.Items, walked);

		var stranger = await SignedInSessionAsync(client, factory);
		var foreign = await SendAsync(client, HttpMethod.Get, path + "?limit=2", stranger);
		Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
	}

	[Fact]
	public async Task A_cursor_taken_from_another_account_still_shows_only_the_callers_payments()
	{
		var (client, session) = await SignedInAsync();
		await CreatePaymentsAsync(client, session, 2);
		var (otherClient, other) = await SignedInAsync();
		await CreatePaymentsAsync(otherClient, other, 3);

		var mine = (await GetAsync(client, session, "/payments")).Items;
		var theirs = await GetAsync(otherClient, other, "/payments?limit=1");
		Assert.NotNull(theirs.Next);

		var viaTheirCursor = await GetAsync(client, session, $"/payments?cursor={theirs.Next}");

		Assert.All(viaTheirCursor.Items, item => Assert.Contains(item, mine));
	}

	private async Task<(HttpClient Client, string Session)> SignedInAsync()
	{
		var client = factory.CreateClient();
		return (client, await SignedInSessionAsync(client, factory));
	}
}
