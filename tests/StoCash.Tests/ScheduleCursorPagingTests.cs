using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;
using static StoCash.Tests.PagedClient;

namespace StoCash.Tests;

/// <summary>
/// Schedules and their instalments in pages, and what every paged route says
/// to a cursor it never issued.
/// </summary>
public sealed class ScheduleCursorPagingTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Schedules_and_their_instalments_page_by_cursor()
	{
		var (client, session) = await SignedInAsync();
		var today = DateOnly.FromDateTime(DateTime.UtcNow);
		Guid first = default;
		for (var i = 0; i < 3; i++)
		{
			var created = await SendAsync(
				client,
				HttpMethod.Post,
				"/schedules",
				session,
				new
				{
					amount = 10m,
					currency = "EUR",
					frequency = "Weekly",
					firstDueDate = today.AddDays(1),
					occurrences = 4,
				}
			);
			Assert.Equal(HttpStatusCode.Created, created.StatusCode);
			first = (await created.Content.ReadFromJsonAsync<Item>())!.Id;
		}

		var all = await GetAsync(client, session, "/schedules");
		Assert.Equal(all.Items, await WalkAsync(client, session, "/schedules", limit: 2));

		var instalments = await GetAsync(client, session, $"/schedules/{first}/payments");
		Assert.NotEmpty(instalments.Items);
		Assert.Equal(
			instalments.Items,
			await WalkAsync(client, session, $"/schedules/{first}/payments", limit: 1)
		);
	}

	[Theory]
	[InlineData("/payments")]
	[InlineData("/schedules")]
	[InlineData("/payments/00000000-0000-0000-0000-000000000001/activity")]
	[InlineData("/connected-mailboxes/00000000-0000-0000-0000-000000000001/inbox")]
	[InlineData("/schedules/00000000-0000-0000-0000-000000000001/payments")]
	public async Task A_cursor_that_was_never_handed_out_is_a_bad_request(string path)
	{
		var (client, session) = await SignedInAsync();

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			path + "?cursor=not-a-cursor",
			session
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	private async Task<(HttpClient Client, string Session)> SignedInAsync()
	{
		var client = factory.CreateClient();
		return (client, await SignedInSessionAsync(client, factory));
	}
}
