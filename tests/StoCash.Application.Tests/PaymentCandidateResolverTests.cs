using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// Which payments a tokenless notification can reach. The freshness window and
/// the deadline are judged in SQL on the instants, so these pin the edges and
/// the case where the notification's own clock is not UTC.
/// </summary>
public sealed class PaymentCandidateResolverTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly TimeSpan Window = TimeSpan.FromDays(7);
	private static readonly DateTimeOffset Noon = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly PaymentCandidateResolver _resolver;
	private int _tokens;

	public PaymentCandidateResolverTests() =>
		_resolver = new PaymentCandidateResolver(
			_database.Context,
			Options.Create(new PaymentOptions { FallbackMatchWindow = Window })
		);

	[Fact]
	public async Task A_payment_created_exactly_a_window_before_is_a_candidate_and_one_older_is_not()
	{
		var onTheEdge = await Add(createdAt: Noon - Window, expiresIn: TimeSpan.FromDays(30));
		await Add(
			createdAt: Noon - Window - TimeSpan.FromMilliseconds(1),
			expiresIn: TimeSpan.FromDays(30)
		);

		var found = await Find(Noon);

		Assert.Equal([onTheEdge.Id], found.Select(payment => payment.Id));
	}

	[Fact]
	public async Task A_payment_with_a_due_date_is_a_candidate_however_old_it_is()
	{
		var dated = await Add(
			createdAt: Noon.AddDays(-90),
			expiresIn: TimeSpan.FromDays(120),
			dueDate: new DateOnly(2026, 5, 9)
		);

		Assert.Equal([dated.Id], (await Find(Noon)).Select(payment => payment.Id));
	}

	[Fact]
	public async Task A_notification_sent_exactly_at_the_deadline_is_in_time_one_sent_after_is_not()
	{
		var payment = await Add(createdAt: Noon.AddHours(-2), expiresIn: TimeSpan.FromHours(2));

		Assert.Single(await Find(payment.ExpiresAt));
		Assert.Empty(await Find(payment.ExpiresAt.AddMilliseconds(1)));
	}

	[Fact]
	public async Task A_request_already_marked_Expired_is_still_reached_by_a_notification_sent_before_it_expired()
	{
		var payment = await Add(createdAt: Noon.AddHours(-3), expiresIn: TimeSpan.FromHours(2));
		payment.TryMarkPaid(null, null, Noon);
		await _database.Context.SaveChangesAsync();
		Assert.Equal(PaymentStatus.Expired, payment.Status);

		Assert.Single(await Find(Noon.AddHours(-1.5)));
		Assert.Empty(await Find(Noon));
	}

	[Fact]
	public async Task The_deadline_is_judged_on_the_instant_whatever_offset_the_notification_carries()
	{
		var payment = await Add(createdAt: Noon.AddHours(-1), expiresIn: TimeSpan.FromHours(1));

		// Noon in UTC is 14:00 at +02:00: the same instant, so still in time.
		var sameInstant = payment.ExpiresAt.ToOffset(TimeSpan.FromHours(2));
		// Its clock reads earlier than the deadline's, but it is a minute later.
		var later = payment.ExpiresAt.AddMinutes(1).ToOffset(TimeSpan.FromHours(-8));

		Assert.Single(await Find(sameInstant));
		Assert.Empty(await Find(later));
	}

	private Task<IReadOnlyList<Payment>> Find(DateTimeOffset receivedAt) =>
		_resolver.FindCandidatesAsync(
			Owner,
			new PaymentNotification("TestBank", null, 25m, "EUR", null, null, receivedAt),
			CancellationToken.None
		);

	private async Task<Payment> Add(
		DateTimeOffset createdAt,
		TimeSpan expiresIn,
		DateOnly? dueDate = null
	)
	{
		var payment = Payment.Create(Owner, 25m, "EUR", $"PAY{++_tokens:D6}", createdAt, expiresIn);
		if (dueDate is not null)
		{
			payment.AttachCollection(new PaymentCollection(DueDate: dueDate));
		}

		_database.Context.Payments.Add(payment);
		await _database.Context.SaveChangesAsync();
		return payment;
	}

	public void Dispose() => _database.Dispose();
}
