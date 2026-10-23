namespace StoCash.Domain.Tests;

public class CollectionPolicyTests
{
	private static readonly DateTimeOffset Created = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);
	private static readonly DateOnly Due = new(2026, 3, 10);
	private static readonly CollectionRules Rules = CollectionRules.Default;

	private static Payment Collected(bool reminders = true, string? email = "luca@example.com")
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			50m,
			"EUR",
			"PAYX7K29Q4M",
			Created,
			TimeSpan.FromDays(60)
		);
		payment.AttachCollection(new PaymentCollection(Due, email, reminders));
		return payment;
	}

	private static PaymentNotice Sent(NoticeKind kind, int year, int month, int day) =>
		PaymentNotice.Record(
			Guid.NewGuid(),
			kind,
			new DateTimeOffset(year, month, day, 8, 0, 0, TimeSpan.Zero)
		);

	private static NoticeKind? Next(Payment payment, DateOnly today, params PaymentNotice[] sent) =>
		CollectionPolicy.Next(payment, sent, today, Rules);

	[Fact]
	public void A_plain_payment_never_causes_email()
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			50m,
			"EUR",
			"PAYX7K29Q4M",
			Created,
			TimeSpan.FromDays(1)
		);

		Assert.Null(Next(payment, new DateOnly(2026, 3, 1)));
	}

	[Fact]
	public void The_request_goes_first_then_nothing_until_the_reminder_window()
	{
		var payment = Collected();

		Assert.Equal(NoticeKind.Request, Next(payment, new DateOnly(2026, 3, 1)));

		var request = Sent(NoticeKind.Request, 2026, 3, 1);
		Assert.Null(Next(payment, new DateOnly(2026, 3, 5), request));
		Assert.Equal(NoticeKind.Reminder, Next(payment, new DateOnly(2026, 3, 8), request));
	}

	[Fact]
	public void The_owner_hearing_about_it_does_not_delay_the_receipt()
	{
		var payment = Collected();
		payment.MarkPaidManually(Created);

		Assert.Equal(
			NoticeKind.Receipt,
			Next(payment, new DateOnly(2026, 3, 2), Sent(NoticeKind.OwnerPaid, 2026, 3, 2))
		);
	}

	[Fact]
	public void Never_two_notices_on_the_same_day()
	{
		var payment = Collected();

		Assert.Null(Next(payment, new DateOnly(2026, 3, 8), Sent(NoticeKind.Request, 2026, 3, 8)));
	}

	[Fact]
	public void Overdue_notices_repeat_at_the_interval_up_to_the_limit_then_tell_the_owner()
	{
		var payment = Collected();
		var history = new List<PaymentNotice>
		{
			Sent(NoticeKind.Request, 2026, 3, 1),
			Sent(NoticeKind.Reminder, 2026, 3, 8),
		};

		Assert.Equal(NoticeKind.Overdue, Next(payment, new DateOnly(2026, 3, 11), [.. history]));

		history.Add(Sent(NoticeKind.Overdue, 2026, 3, 11));
		Assert.Null(Next(payment, new DateOnly(2026, 3, 13), [.. history]));
		Assert.Equal(NoticeKind.Overdue, Next(payment, new DateOnly(2026, 3, 14), [.. history]));

		history.Add(Sent(NoticeKind.Overdue, 2026, 3, 14));
		history.Add(Sent(NoticeKind.Overdue, 2026, 3, 17));
		Assert.Equal(
			NoticeKind.OwnerOverdue,
			Next(payment, new DateOnly(2026, 3, 20), [.. history])
		);

		history.Add(Sent(NoticeKind.OwnerOverdue, 2026, 3, 20));
		Assert.Null(Next(payment, new DateOnly(2026, 4, 30), [.. history]));
	}

	[Fact]
	public void A_paid_payment_tells_the_owner_then_thanks_the_payer()
	{
		var payment = Collected();
		payment.MarkPaidManually(Created);

		Assert.Equal(NoticeKind.OwnerPaid, Next(payment, new DateOnly(2026, 3, 2)));
		Assert.Equal(
			NoticeKind.Receipt,
			Next(payment, new DateOnly(2026, 3, 3), Sent(NoticeKind.OwnerPaid, 2026, 3, 2))
		);
	}

	[Fact]
	public void Without_reminders_the_payer_hears_nothing_but_the_owner_still_does()
	{
		var payment = Collected(reminders: false);

		Assert.Null(Next(payment, new DateOnly(2026, 3, 20)));

		payment.MarkPaidManually(Created);
		Assert.Equal(NoticeKind.OwnerPaid, Next(payment, new DateOnly(2026, 3, 21)));
		Assert.Null(
			Next(payment, new DateOnly(2026, 3, 22), Sent(NoticeKind.OwnerPaid, 2026, 3, 21))
		);
	}

	[Fact]
	public void Asking_for_reminders_without_an_address_turns_them_off()
	{
		Assert.False(Collected(reminders: true, email: null).RemindersEnabled);
	}
}
