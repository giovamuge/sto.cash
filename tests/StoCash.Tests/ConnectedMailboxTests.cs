using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Connecting a mailbox and getting a filter for it, end to end against the
/// real host. The point of the whole feature is one line of the generated
/// filter: what it forwards to has to be this account's own address and
/// nobody else's.
/// </summary>
public sealed class ConnectedMailboxTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private static Task<HttpResponseMessage> CreateMailboxAsync(
		HttpClient client,
		string session,
		string address
	) =>
		SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address, provider = "Gmail" }
		);

	private static async Task<MailboxPayload> ConnectAsync(
		HttpClient client,
		string session,
		string address
	)
	{
		var response = await CreateMailboxAsync(client, session, address);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<MailboxPayload>())!;
	}

	private static async Task<SourcePayload> AddSourceAsync(
		HttpClient client,
		string session,
		Guid mailboxId
	)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/notification-sources",
			session,
			new
			{
				connectedMailboxId = mailboxId,
				displayName = "Intesa Sanpaolo",
				senderPattern = "@intesasanpaolo.com",
				filterFormat = "Gmail",
			}
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<SourcePayload>())!;
	}

	[Fact]
	public async Task Connecting_a_mailbox_issues_an_address_on_the_ingest_domain()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var mailbox = await ConnectAsync(client, session, "anna@gmail.com");

		Assert.EndsWith($"@{StoCashHostFactory.IngestDomain}", mailbox.IngestAddress);
		Assert.Equal("Pending", mailbox.State);
	}

	/// <summary>
	/// Two customers of the same bank are the case that broke before: with one
	/// shared destination there was nothing in an arriving message saying whose
	/// it was, and whoever registered the sender pattern first received
	/// everyone's notifications.
	/// </summary>
	[Fact]
	public async Task Two_accounts_get_different_ingest_addresses()
	{
		var client = factory.CreateClient();

		var mine = await ConnectAsync(
			client,
			await SignedInSessionAsync(client, factory),
			"anna@gmail.com"
		);
		var theirs = await ConnectAsync(
			client,
			await SignedInSessionAsync(client, factory),
			"anna@gmail.com"
		);

		Assert.NotEqual(mine.IngestAddress, theirs.IngestAddress);
	}

	[Fact]
	public async Task The_generated_filter_forwards_to_that_mailboxs_own_address()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var mailbox = await ConnectAsync(client, session, "anna@gmail.com");
		var source = await AddSourceAsync(client, session, mailbox.Id);

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/notification-sources/{source.Id}/filter",
			session
		);
		response.EnsureSuccessStatusCode();

		var filter = await response.Content.ReadAsStringAsync();
		Assert.Contains($"name='forwardTo' value='{mailbox.IngestAddress}'", filter);
	}

	[Fact]
	public async Task A_source_cannot_be_attached_to_someone_elses_mailbox()
	{
		var client = factory.CreateClient();
		var theirs = await ConnectAsync(
			client,
			await SignedInSessionAsync(client, factory),
			"anna@gmail.com"
		);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/notification-sources",
			await SignedInSessionAsync(client, factory),
			new
			{
				connectedMailboxId = theirs.Id,
				displayName = "Intesa Sanpaolo",
				senderPattern = "@intesasanpaolo.com",
				filterFormat = "Gmail",
			}
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	private sealed record MailboxPayload(Guid Id, string IngestAddress, string State);

	private sealed record SourcePayload(Guid Id, Guid ConnectedMailboxId);
}
