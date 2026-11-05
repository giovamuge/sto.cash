using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Domain.Mailboxes;
using StoCash.Infrastructure.Persistence;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// One error model: a refusal is a problem document with a stable code, and
/// the ingestion status tells an owner about their own mail only.
/// </summary>
public sealed class ProblemDetailsTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private sealed record ProblemPayload(int Status, string? Detail, string Code);

	private sealed record StatusPayload(DateTimeOffset? LastIngestedAt);

	[Fact]
	public async Task A_refused_input_is_a_problem_document_with_a_code_and_the_reason()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = -5, currency = "EUR" }
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
		var problem = await response.Content.ReadFromJsonAsync<ProblemPayload>();
		Assert.Equal(400, problem!.Status);
		Assert.Equal("invalid_request", problem.Code);
		Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
	}

	[Fact]
	public async Task A_malformed_cursor_and_a_taken_address_each_have_their_own_code()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var cursor = await SendAsync(client, HttpMethod.Get, "/payments?cursor=nonsense", session);
		Assert.Equal(
			"invalid_cursor",
			(await cursor.Content.ReadFromJsonAsync<ProblemPayload>())!.Code
		);

		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var again = await client.PostAsJsonAsync(
			"/auth/register",
			new { email, password = Password }
		);
		Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
		Assert.Equal(
			"email_taken",
			(await again.Content.ReadFromJsonAsync<ProblemPayload>())!.Code
		);
	}

	[Fact]
	public async Task A_missing_credential_is_a_401_problem_with_the_unauthorized_code()
	{
		var response = await factory.CreateClient().GetAsync("/payments");

		await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "unauthorized");
	}

	[Fact]
	public async Task A_key_without_the_scope_is_a_403_problem_with_the_forbidden_code()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var issued = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new { name = "k" }
		);
		var key = (await issued.Content.ReadFromJsonAsync<KeyPayload>())!.Secret;

		var response = await SendAsync(client, HttpMethod.Get, "/me/summary", key);

		await AssertProblemAsync(response, HttpStatusCode.Forbidden, "forbidden");
	}

	[Fact]
	public async Task An_unknown_payment_and_an_unknown_route_are_404_problems()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var payment = await SendAsync(
			client,
			HttpMethod.Get,
			$"/payments/{Guid.NewGuid()}",
			session
		);
		var route = await SendAsync(client, HttpMethod.Get, "/no/such/route", session);

		await AssertProblemAsync(payment, HttpStatusCode.NotFound, "not_found");
		await AssertProblemAsync(route, HttpStatusCode.NotFound, "not_found");
	}

	[Fact]
	public async Task The_relay_keeps_its_bare_statuses()
	{
		var response = await factory
			.CreateClient()
			.PostAsync("/inbound/email", new ByteArrayContent([]));

		Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
		Assert.Empty(await response.Content.ReadAsByteArrayAsync());
	}

	private static async Task AssertProblemAsync(
		HttpResponseMessage response,
		HttpStatusCode status,
		string code
	)
	{
		Assert.Equal(status, response.StatusCode);
		Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
		var problem = await response.Content.ReadFromJsonAsync<ProblemPayload>();
		Assert.Equal((int)status, problem!.Status);
		Assert.Equal(code, problem.Code);
	}

	private sealed record KeyPayload(string Secret);

	[Fact]
	public async Task The_ingestion_status_does_not_show_what_the_shared_mailbox_did_for_others()
	{
		// The IMAP checkpoint belongs to the shared ingestion mailbox: in Cloud
		// it says how everyone's mail is doing, which is not for a caller to see.
		using (var scope = factory.Services.CreateScope())
		{
			var db = scope.ServiceProvider.GetRequiredService<StoCashDbContext>();
			db.MailboxCheckpoints.Add(
				MailboxCheckpoint.Create("INBOX", 1, 10, DateTimeOffset.UtcNow)
			);
			await db.SaveChangesAsync();
		}

		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(client, HttpMethod.Get, "/ingestion/status", session);

		response.EnsureSuccessStatusCode();
		Assert.Null((await response.Content.ReadFromJsonAsync<StatusPayload>())!.LastIngestedAt);
	}
}
