using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Plans;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>The Cloud plans through the real host: what /me/plan reports, and what Free refuses.</summary>
public sealed class PlanEndpointTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task A_new_account_is_on_free_and_sees_its_usage()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		await CreatePaymentAsync(client, session);

		var plan = await PlanAsync(client, session);

		Assert.Equal("free", plan.Plan);
		Assert.Equal(1, plan.Limits.Mailboxes);
		Assert.False(plan.Limits.BankFeed);
		Assert.Equal(1, plan.Usage.PaymentsThisMonth);
	}

	[Fact]
	public async Task Free_refuses_a_second_mailbox_with_plan_limit_and_pro_takes_it()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		Assert.Equal(
			HttpStatusCode.Created,
			(await ConnectAsync(client, session, "a@gmail.com")).StatusCode
		);

		var refused = await ConnectAsync(client, session, "b@gmail.com");
		Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
		Assert.Contains("plan_limit", await refused.Content.ReadAsStringAsync());

		// The same address again is not a new mailbox.
		Assert.Equal(
			HttpStatusCode.Created,
			(await ConnectAsync(client, session, "a@gmail.com")).StatusCode
		);

		await GrantProAsync(client, factory, session);
		Assert.Equal(
			HttpStatusCode.Created,
			(await ConnectAsync(client, session, "b@gmail.com")).StatusCode
		);
		Assert.Equal("pro", (await PlanAsync(client, session)).Plan);
	}

	/// <summary>Puts the session's account on Pro for a year, as the operator's command would.</summary>
	internal static async Task GrantProAsync(
		HttpClient client,
		StoCashHostFactory factory,
		string session
	)
	{
		var me = await SendAsync(client, HttpMethod.Get, "/auth/me", session);
		var user = (await me.Content.ReadFromJsonAsync<UserPayload>())!;

		using var scope = factory.Services.CreateScope();
		await scope
			.ServiceProvider.GetRequiredService<PlanService>()
			.SetProUntilAsync(user.Id, DateTimeOffset.UtcNow.AddYears(1));
	}

	private static Task<HttpResponseMessage> ConnectAsync(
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

	private static async Task CreatePaymentAsync(HttpClient client, string session)
	{
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 10m, currency = "EUR" }
		);
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
	}

	private static async Task<PlanPayload> PlanAsync(HttpClient client, string session)
	{
		var response = await SendAsync(client, HttpMethod.Get, "/me/plan", session);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		return (await response.Content.ReadFromJsonAsync<PlanPayload>())!;
	}

	private sealed record UserPayload(Guid Id);

	private sealed record PlanPayload(string? Plan, LimitsPayload Limits, UsagePayload Usage);

	private sealed record LimitsPayload(int? Mailboxes, int? PaymentsPerMonth, bool BankFeed);

	private sealed record UsagePayload(int Mailboxes, int PaymentsThisMonth);
}
