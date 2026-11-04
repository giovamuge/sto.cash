using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>One filter for every bank on a mailbox, and removing only one's own.</summary>
public sealed class ConnectedMailboxSetupTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task The_mailbox_filter_carries_every_bank_in_one_rule()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var mailbox = await ConnectAsync(client, session);
		await AddSourceAsync(client, session, mailbox.Id, "@intesasanpaolo.com");
		await AddSourceAsync(client, session, mailbox.Id, "@fineco.it");

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/connected-mailboxes/{mailbox.Id}/filter",
			session
		);
		response.EnsureSuccessStatusCode();

		var filter = await response.Content.ReadAsStringAsync();
		Assert.Single(filter.Split("<entry>")[1..]);
		Assert.Contains("from:@intesasanpaolo.com OR from:@fineco.it OR", filter);
		Assert.Contains($"value='{mailbox.IngestAddress}'", filter);
	}

	[Fact]
	public async Task A_mailbox_with_no_bank_has_no_filter()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var mailbox = await ConnectAsync(client, session);

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/connected-mailboxes/{mailbox.Id}/filter",
			session
		);

		Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
	}

	[Fact]
	public async Task Only_the_owner_removes_a_bank_or_a_mailbox()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var stranger = await SignedInSessionAsync(client, factory);
		var mailbox = await ConnectAsync(client, session);
		var source = await AddSourceAsync(client, session, mailbox.Id, "@intesasanpaolo.com");

		Assert.Equal(
			HttpStatusCode.NotFound,
			(
				await SendAsync(
					client,
					HttpMethod.Delete,
					$"/notification-sources/{source}",
					stranger
				)
			).StatusCode
		);
		Assert.Equal(
			HttpStatusCode.NotFound,
			(
				await SendAsync(
					client,
					HttpMethod.Delete,
					$"/connected-mailboxes/{mailbox.Id}",
					stranger
				)
			).StatusCode
		);
		Assert.Equal(
			HttpStatusCode.NoContent,
			(
				await SendAsync(
					client,
					HttpMethod.Delete,
					$"/notification-sources/{source}",
					session
				)
			).StatusCode
		);
		Assert.Equal(
			HttpStatusCode.NoContent,
			(
				await SendAsync(
					client,
					HttpMethod.Delete,
					$"/connected-mailboxes/{mailbox.Id}",
					session
				)
			).StatusCode
		);
	}

	private static async Task<MailboxPayload> ConnectAsync(HttpClient client, string session)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address = "anna@gmail.com", provider = "Gmail" }
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<MailboxPayload>())!;
	}

	private static async Task<Guid> AddSourceAsync(
		HttpClient client,
		string session,
		Guid mailboxId,
		string senderPattern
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
				displayName = senderPattern,
				senderPattern,
				filterFormat = "Gmail",
			}
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<IdPayload>())!.Id;
	}

	private sealed record MailboxPayload(Guid Id, string IngestAddress);

	private sealed record IdPayload(Guid Id);
}
