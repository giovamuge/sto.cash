using System.Net;
using System.Net.Http.Json;
using System.Text;
using static StoCash.Tests.AuthTestClient;
using static StoCash.Tests.PagedClient;

namespace StoCash.Tests;

/// <summary>
/// The owner's inbox across all their mailboxes in one paged list, newest
/// first, scoped to the owner.
/// </summary>
public sealed class UnifiedInboxEndpointTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Every_mailbox_of_the_owner_is_in_one_paged_list_and_nobody_elses()
	{
		var client = factory.CreateClient();
		var anna = await SignedInSessionAsync(client, factory);
		var marco = await SignedInSessionAsync(client, factory);
		await PlanEndpointTests.GrantProAsync(client, factory, anna);

		var first = await ConnectAsync(client, anna, "anna@gmail.com");
		var second = await ConnectAsync(client, anna, "anna.work@gmail.com");
		for (var index = 0; index < 3; index++)
		{
			var target = index % 2 == 0 ? first : second;
			await RelayAsync(client, target.IngestAddress, $"Message {index}");
		}

		var all = await WalkAsync(client, anna, "/connected-mailboxes/inbox", 2);
		Assert.Equal(3, all.Count);
		Assert.Equal(all.Count, all.Select(entry => entry.Id).Distinct().Count());

		var firstPage = await GetAsync(client, anna, "/connected-mailboxes/inbox?limit=2");
		Assert.Equal(2, firstPage.Items.Count);
		Assert.NotNull(firstPage.Next);

		var only = await EntriesAsync(client, anna, $"?mailbox={second.Id}");
		var entry = Assert.Single(only);
		Assert.Equal(second.Id, entry.ConnectedMailboxId);

		Assert.Empty(await EntriesAsync(client, marco, ""));
		Assert.Empty(await EntriesAsync(client, marco, $"?mailbox={first.Id}"));
	}

	[Fact]
	public async Task A_cursor_that_was_never_issued_is_a_bad_request()
	{
		var client = factory.CreateClient();
		var anna = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			"/connected-mailboxes/inbox?cursor=nonsense",
			anna
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	private static async Task<MailboxPayload> ConnectAsync(
		HttpClient client,
		string session,
		string address
	)
	{
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address, provider = "Gmail" }
		);
		return (await created.Content.ReadFromJsonAsync<MailboxPayload>())!;
	}

	private static async Task RelayAsync(HttpClient client, string ingestAddress, string subject)
	{
		var relayed = await client.SendAsync(
			InboundRelayTests.Relay(
				Encoding.UTF8.GetBytes(
					$"From: notifications@testbank.example\r\nSubject: {subject}\r\n"
						+ "Content-Type: text/plain\r\n\r\nBody.\r\n"
				),
				ingestAddress
			)
		);
		Assert.Equal(HttpStatusCode.Accepted, relayed.StatusCode);
	}

	private static async Task<List<EntryPayload>> EntriesAsync(
		HttpClient client,
		string session,
		string query
	)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/connected-mailboxes/inbox{query}",
			session
		);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		return (await response.Content.ReadFromJsonAsync<List<EntryPayload>>())!;
	}

	private sealed record MailboxPayload(Guid Id, string IngestAddress);

	private sealed record EntryPayload(Guid ConnectedMailboxId);
}
