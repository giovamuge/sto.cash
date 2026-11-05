using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>Due dates, manual settlement and recurring requests through the real host.</summary>
public sealed class CollectionTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

	[Fact]
	public async Task A_request_with_a_due_date_stays_payable_past_it_and_can_be_marked_paid()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var due = Today.AddDays(40);

		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new
			{
				amount = 50m,
				currency = "EUR",
				dueDate = due,
				payerEmail = "Luca@Example.com",
			}
		);
		var payment = (await created.Content.ReadFromJsonAsync<PaymentPayload>())!;

		Assert.Equal(due, payment.DueDate);
		Assert.Equal("luca@example.com", payment.PayerEmail);
		Assert.True(payment.RemindersEnabled);
		Assert.True(DateOnly.FromDateTime(payment.ExpiresAt.UtcDateTime) > due);

		var paid = await SendAsync(
			client,
			HttpMethod.Post,
			$"/payments/{payment.Id}/mark-paid",
			session
		);
		Assert.Equal("Paid", (await paid.Content.ReadFromJsonAsync<PaymentPayload>())!.Status);

		var again = await SendAsync(
			client,
			HttpMethod.Post,
			$"/payments/{payment.Id}/mark-paid",
			session
		);
		Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
	}

	[Fact]
	public async Task A_schedule_starting_soon_issues_its_first_instalment_at_once()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/schedules",
			session,
			new
			{
				amount = 500m,
				currency = "EUR",
				frequency = "Monthly",
				firstDueDate = Today.AddDays(2),
				description = "Affitto",
			}
		);
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		var schedule = (await created.Content.ReadFromJsonAsync<SchedulePayload>())!;
		Assert.Equal(Today.AddDays(2).AddMonths(1), schedule.NextDueDate);

		var list = await SendAsync(
			client,
			HttpMethod.Get,
			$"/schedules/{schedule.Id}/payments",
			session
		);
		var instalment = Assert.Single(
			(await list.Content.ReadFromJsonAsync<List<PaymentPayload>>())!
		);
		Assert.Equal(Today.AddDays(2), instalment.DueDate);
		Assert.Equal(schedule.Id, instalment.ScheduleId);

		var paused = await SendAsync(
			client,
			HttpMethod.Post,
			$"/schedules/{schedule.Id}/pause",
			session
		);
		Assert.Equal(HttpStatusCode.NoContent, paused.StatusCode);
	}

	private sealed record PaymentPayload(
		Guid Id,
		string Status,
		DateOnly? DueDate,
		string? PayerEmail,
		bool RemindersEnabled,
		Guid? ScheduleId,
		DateTimeOffset ExpiresAt
	);

	private sealed record SchedulePayload(Guid Id, DateOnly? NextDueDate);
}
