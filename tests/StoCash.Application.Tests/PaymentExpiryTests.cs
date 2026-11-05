using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// A request nobody paid in time becomes Expired without waiting for a
/// notification to touch it. Done in one statement, so the row version has to
/// be bumped by hand, and money the bank sent before the deadline must still
/// settle a request that has since been marked.
/// </summary>
public sealed class PaymentExpiryTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly ReconciliationFixture _fixture = new();
	private int _tokens;

	[Fact]
	public async Task Pending_requests_past_their_deadline_become_Expired_and_others_do_not()
	{
		var overdue = await AddAsync(expiresIn: TimeSpan.FromHours(-2));
		var onTheDeadline = await AddAsync(expiresIn: TimeSpan.Zero);
		var open = await AddAsync(expiresIn: TimeSpan.FromHours(2));
		var paid = await AddAsync(expiresIn: TimeSpan.FromHours(-2));
		paid.TryMarkPaid(null, null, _fixture.Now.AddHours(-3));
		var review = await AddAsync(expiresIn: TimeSpan.FromHours(-2));
		review.FlagForReview(_fixture.Now.AddHours(-3));
		await _fixture.Context.SaveChangesAsync();

		var expired = await _fixture.Payments.ExpireOverdueAsync();

		Assert.Equal(1, expired);
		Assert.Equal(PaymentStatus.Expired, await StatusAsync(overdue));
		Assert.Equal(PaymentStatus.Pending, await StatusAsync(onTheDeadline));
		Assert.Equal(PaymentStatus.Pending, await StatusAsync(open));
		Assert.Equal(PaymentStatus.Paid, await StatusAsync(paid));
		Assert.Equal(PaymentStatus.NeedsReview, await StatusAsync(review));
	}

	[Fact]
	public async Task The_row_version_moves_so_a_writer_holding_the_old_row_loses()
	{
		var overdue = await AddAsync(expiresIn: TimeSpan.FromHours(-2));
		var before = await VersionAsync(overdue);

		await _fixture.Payments.ExpireOverdueAsync();

		Assert.Equal(before + 1, await VersionAsync(overdue));
		// The tracked copy still carries the old version: saving it now is refused.
		overdue.TryMarkPaid(null, null, _fixture.Now.AddHours(-3));
		await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
			_fixture.Context.SaveChangesAsync()
		);
	}

	[Fact]
	public async Task A_request_marked_Expired_is_still_settled_by_a_notification_sent_before_it_expired()
	{
		var overdue = await AddAsync(expiresIn: TimeSpan.FromHours(-2));
		await _fixture.Payments.ExpireOverdueAsync();
		_fixture.Context.ChangeTracker.Clear();
		var sentInTime = overdue.ExpiresAt.AddMinutes(-30);

		var result = await _fixture.Service.ReconcileAsync(
			new PaymentNotification("TestBank", overdue.Token, null, null, null, null, sentInTime),
			Owner
		);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(PaymentStatus.Paid, await StatusAsync(overdue));
	}

	[Fact]
	public async Task A_notification_sent_after_the_deadline_settles_nothing()
	{
		var overdue = await AddAsync(expiresIn: TimeSpan.FromHours(-2));
		await _fixture.Payments.ExpireOverdueAsync();
		_fixture.Context.ChangeTracker.Clear();

		await _fixture.Service.ReconcileAsync(
			new PaymentNotification(
				"TestBank",
				overdue.Token,
				null,
				null,
				null,
				null,
				overdue.ExpiresAt.AddMinutes(1)
			),
			Owner
		);

		Assert.Equal(PaymentStatus.Expired, await StatusAsync(overdue));
	}

	private async Task<Payment> AddAsync(TimeSpan expiresIn)
	{
		var now = _fixture.Now;
		var payment = Payment.Create(
			Owner,
			10m,
			"EUR",
			$"PAY{++_tokens:D6}",
			now.AddDays(-1),
			expiresIn + TimeSpan.FromDays(1)
		);
		_fixture.Context.Payments.Add(payment);
		await _fixture.Context.SaveChangesAsync();
		return payment;
	}

	private async Task<PaymentStatus> StatusAsync(Payment payment) =>
		await _fixture
			.Context.Payments.AsNoTracking()
			.Where(candidate => candidate.Id == payment.Id)
			.Select(candidate => candidate.Status)
			.SingleAsync();

	private async Task<long> VersionAsync(Payment payment) =>
		await _fixture
			.Context.Payments.AsNoTracking()
			.Where(candidate => candidate.Id == payment.Id)
			.Select(candidate => EF.Property<long>(candidate, "Version"))
			.SingleAsync();

	public void Dispose() => _fixture.Dispose();
}
