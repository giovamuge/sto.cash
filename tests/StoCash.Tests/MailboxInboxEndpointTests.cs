using System.Net;
using System.Net.Http.Json;
using System.Text;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The sto.cash inbox through the real host: a message relayed to an ingest
/// address shows up for that mailbox's owner, with what became of it, and for
/// nobody else.
/// </summary>
public sealed class MailboxInboxEndpointTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task A_relayed_message_appears_in_its_owners_inbox_only()
	{
		var client = factory.CreateClient();
		var anna = await SignedInSessionAsync(client, factory);
		var marco = await SignedInSessionAsync(client, factory);

		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			anna,
			new { address = "anna@gmail.com", provider = "Gmail" }
		);
		var mailbox = (await created.Content.ReadFromJsonAsync<MailboxPayload>())!;

		var relayed = await client.SendAsync(
			InboundRelayTests.Relay(
				Encoding.UTF8.GetBytes(
					"From: notifications@testbank.example\r\n"
						+ "Subject: Estratto conto\r\n"
						+ "Content-Type: text/plain\r\n\r\n"
						+ "Il tuo estratto conto è disponibile.\r\n"
				),
				mailbox.IngestAddress
			)
		);
		Assert.Equal(HttpStatusCode.Accepted, relayed.StatusCode);

		var annas = await InboxAsync(client, anna, mailbox.Id);
		var entry = Assert.Single(annas);
		Assert.Equal("notifications@testbank.example", entry.From);
		Assert.Equal("Estratto conto", entry.Subject);
		Assert.Null(entry.Body);

		Assert.Empty(await InboxAsync(client, marco, mailbox.Id));
	}

	private static async Task<List<EntryPayload>> InboxAsync(
		HttpClient client,
		string session,
		Guid mailboxId
	)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/connected-mailboxes/{mailboxId}/inbox",
			session
		);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		return (await response.Content.ReadFromJsonAsync<List<EntryPayload>>())!;
	}

	private sealed record MailboxPayload(Guid Id, string IngestAddress);

	private sealed record EntryPayload(string From, string? Subject, string Kind, string? Body);
}
