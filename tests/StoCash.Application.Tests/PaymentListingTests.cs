namespace StoCash.Application.Tests;

/// <summary>
/// The owner's payments in pages: newest first, and each row exactly once
/// however many share a moment.
/// </summary>
public sealed class PaymentListingTests : IDisposable
{
	private static readonly Guid Owner = PaymentLedger.Owner;
	private static readonly DateTimeOffset Noon = PaymentLedger.Noon;

	private readonly PaymentLedger _ledger = new();

	[Fact]
	public async Task Pages_cover_every_payment_once_newest_first_even_when_dates_tie()
	{
		// Four share a moment (written with different offsets), three do not.
		await _ledger.AddAsync(Noon.AddHours(-3));
		await _ledger.AddAsync(Noon.AddHours(-1));
		await _ledger.AddAsync(Noon, TimeSpan.FromHours(2));
		await _ledger.AddAsync(Noon, TimeSpan.Zero);
		await _ledger.AddAsync(Noon, TimeSpan.FromHours(-5));
		await _ledger.AddAsync(Noon, TimeSpan.FromHours(1));
		await _ledger.AddAsync(Noon.AddHours(1));

		var seen = new List<Payment>();
		PageCursor? after = null;
		do
		{
			var page = await _ledger.Payments.ListAsync(
				Owner,
				null,
				new PageRequest(3, null, after)
			);
			seen.AddRange(page.Items);
			after = page.Next;
		} while (after is not null);

		Assert.Equal(7, seen.Count);
		Assert.Equal(7, seen.Select(payment => payment.Id).Distinct().Count());
		Assert.Equal(
			seen.OrderByDescending(payment => payment.CreatedAt)
				.Select(payment => payment.CreatedAt),
			seen.Select(payment => payment.CreatedAt)
		);
	}

	[Fact]
	public async Task Without_paging_the_whole_list_comes_back_and_there_is_nothing_next()
	{
		for (var i = 0; i < 5; i++)
		{
			await _ledger.AddAsync(Noon.AddMinutes(i));
		}

		var page = await _ledger.Payments.ListAsync(Owner, null, PageRequest.Everything);

		Assert.Equal(5, page.Items.Count);
		Assert.Null(page.Next);
	}

	[Fact]
	public async Task The_last_page_has_no_next_even_when_it_is_exactly_full()
	{
		for (var i = 0; i < 4; i++)
		{
			await _ledger.AddAsync(Noon.AddMinutes(i));
		}

		var first = await _ledger.Payments.ListAsync(Owner, null, new PageRequest(2, null, null));
		var second = await _ledger.Payments.ListAsync(
			Owner,
			null,
			new PageRequest(2, null, first.Next)
		);

		Assert.NotNull(first.Next);
		Assert.Equal(2, second.Items.Count);
		Assert.Null(second.Next);
	}

	[Fact]
	public async Task An_offset_still_skips_rows_for_clients_that_page_that_way()
	{
		for (var i = 0; i < 5; i++)
		{
			await _ledger.AddAsync(Noon.AddMinutes(i));
		}

		var all = await _ledger.Payments.ListAsync(Owner, null, PageRequest.Everything);
		var second = await _ledger.Payments.ListAsync(Owner, null, new PageRequest(2, 2, null));

		Assert.Equal(all.Items.Skip(2).Take(2).Select(p => p.Id), second.Items.Select(p => p.Id));
	}

	public void Dispose() => _ledger.Dispose();
}
