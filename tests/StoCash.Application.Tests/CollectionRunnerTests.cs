using StoCash.Domain.Schedules;

namespace StoCash.Application.Tests;

/// <summary>
/// The collection job over weeks of simulated mornings: what a payer and an
/// owner actually receive, and what they never receive twice.
/// </summary>
public class CollectionRunnerTests
{
	private static Task<Payment> RequestAsync(CollectionFixture fixture, DateOnly due) =>
		fixture.Payments.CreateAsync(
			fixture.Owner,
			50m,
			"EUR",
			description: "Cena",
			payerName: "Luca",
			collection: new PaymentCollection(due, "luca@example.com")
		);

	[Fact]
	public async Task An_unpaid_request_gets_request_reminder_then_three_overdue_then_the_owner_is_told()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		await RequestAsync(fixture, new DateOnly(2026, 3, 10));

		await fixture.RunDailyUntilAsync(new DateOnly(2026, 4, 5));

		var subjects = fixture.Mail.SentMessages.Select(message => message.Subject).ToList();
		Assert.Equal(6, subjects.Count);
		Assert.StartsWith("Anna Rossi ti chiede 50,00 €", subjects[0]);
		Assert.StartsWith("Promemoria", subjects[1]);
		Assert.All(subjects[2..5], subject => Assert.StartsWith("Pagamento scaduto", subject));
		Assert.StartsWith("Non ancora pagato", subjects[5]);
		Assert.Equal("anna@example.com", fixture.Mail.SentMessages[5].To);
	}

	[Fact]
	public async Task A_paid_request_stops_the_reminders_and_sends_a_receipt()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		var payment = await RequestAsync(fixture, new DateOnly(2026, 3, 10));
		await fixture.Runner.RunOnceAsync();

		// Reconciliation settles it; the job notices on its next run.
		payment.TryMarkPaid(50m, "EUR", fixture.Time.GetUtcNow(), fixture.Time.GetUtcNow());
		await fixture.Context.SaveChangesAsync();
		fixture.Mail.SentMessages.Clear();

		await fixture.RunDailyUntilAsync(new DateOnly(2026, 4, 5));

		Assert.Collection(
			fixture.Mail.SentMessages,
			owner => Assert.StartsWith("Hai ricevuto 50,00 €", owner.Subject),
			receipt => Assert.Equal("luca@example.com", receipt.To)
		);
	}

	[Fact]
	public async Task Running_twice_the_same_morning_sends_nothing_new()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		await RequestAsync(fixture, new DateOnly(2026, 3, 10));

		await fixture.Runner.RunOnceAsync();
		await fixture.Runner.RunOnceAsync();

		Assert.Single(fixture.Mail.SentMessages);
	}

	[Fact]
	public async Task A_failed_send_is_retried_on_the_next_run()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		await RequestAsync(fixture, new DateOnly(2026, 3, 10));

		fixture.Mail.ShouldThrow = true;
		var failed = await fixture.Runner.RunOnceAsync();
		fixture.Mail.ShouldThrow = false;
		await fixture.Runner.RunOnceAsync();

		Assert.Equal(1, failed.Failed);
		Assert.Single(fixture.Mail.SentMessages);
	}

	[Fact]
	public async Task Marking_paid_by_hand_does_not_email_the_owner_about_it()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		var payment = await RequestAsync(fixture, new DateOnly(2026, 3, 10));
		await fixture.Payments.MarkPaidAsync(fixture.Owner, payment.Id);

		await fixture.Runner.RunOnceAsync();

		Assert.Equal("luca@example.com", Assert.Single(fixture.Mail.SentMessages).To);
	}

	[Fact]
	public async Task A_monthly_schedule_issues_each_instalment_ahead_of_its_due_date()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		var schedule = await fixture.Schedules.CreateAsync(
			fixture.Owner,
			new ScheduleTerms(500m, "EUR", "Affitto", "Luca", "luca@example.com"),
			Frequency.Monthly,
			1,
			new DateOnly(2026, 3, 5),
			occurrences: 3
		);

		await fixture.RunDailyUntilAsync(new DateOnly(2026, 6, 1));

		var instalments = await fixture.Schedules.ListOccurrencesAsync(fixture.Owner, schedule.Id);
		Assert.Equal(
			[new DateOnly(2026, 5, 5), new DateOnly(2026, 4, 5), new DateOnly(2026, 3, 5)],
			instalments.Select(payment => payment.DueDate!.Value)
		);
		Assert.Equal(3, instalments.Select(payment => payment.Token).Distinct().Count());
		Assert.Equal(
			ScheduleStatus.Ended,
			(await fixture.Schedules.GetAsync(fixture.Owner, schedule.Id))!.Status
		);
	}
}
