namespace StoCash.Application.Tests;

/// <summary>
/// What bounds a page of payments: the status asked for, the cap on its size,
/// and the owner — whatever cursor a caller brings.
/// </summary>
public sealed class PaymentListingScopeTests : IDisposable
{
	private static readonly Guid Owner = PaymentLedger.Owner;
	private static readonly DateTimeOffset Noon = PaymentLedger.Noon;

	private readonly PaymentLedger _ledger = new();

	[Fact]
	public async Task The_status_filter_holds_on_every_page()
	{
		for (var i = 0; i < 6; i++)
		{
			var payment = await _ledger.AddAsync(Noon.AddMinutes(i));
			if (i % 2 == 0)
			{
				payment.TryMarkPaid(null, null, Noon);
			}
		}

		await _ledger.Context.SaveChangesAsync();

		var first = await _ledger.Payments.ListAsync(
			Owner,
			PaymentStatus.Paid,
			new PageRequest(2, null, null)
		);
		var second = await _ledger.Payments.ListAsync(
			Owner,
			PaymentStatus.Paid,
			new PageRequest(2, null, first.Next)
		);

		var paid = first.Items.Concat(second.Items).ToList();
		Assert.Equal(3, paid.Count);
		Assert.All(paid, payment => Assert.Equal(PaymentStatus.Paid, payment.Status));
	}

	[Fact]
	public async Task A_page_is_never_larger_than_the_cap()
	{
		for (var i = 0; i < PageRequest.MaxLimit + 5; i++)
		{
			await _ledger.AddAsync(Noon.AddSeconds(i));
		}

		var page = await _ledger.Payments.ListAsync(
			Owner,
			null,
			new PageRequest(100_000, null, null)
		);

		Assert.Equal(PageRequest.MaxLimit, page.Items.Count);
		Assert.NotNull(page.Next);
	}

	[Fact]
	public async Task A_cursor_taken_from_another_owners_list_still_shows_only_the_callers_payments()
	{
		var mine = await _ledger.AddAsync(Noon);
		var theirs = await _ledger.AddAsync(Guid.NewGuid(), Noon.AddHours(1));

		var page = await _ledger.Payments.ListAsync(
			Owner,
			null,
			new PageRequest(10, null, PageCursor.At(theirs.CreatedAt.AddHours(1), Guid.NewGuid()))
		);

		Assert.Equal([mine.Id], page.Items.Select(payment => payment.Id));
	}

	public void Dispose() => _ledger.Dispose();
}
