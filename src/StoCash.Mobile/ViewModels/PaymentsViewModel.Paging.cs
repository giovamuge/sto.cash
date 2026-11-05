using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.ViewModels;

/// <summary>The ledger a page at a time, as the list is scrolled.</summary>
internal sealed partial class PaymentsViewModel
{
	/// <summary>The next page, when the list is scrolled near its end. Overlapping calls do nothing.</summary>
	internal async Task LoadMoreAsync()
	{
		if (_next is null || LoadingMore || Busy)
		{
			return;
		}

		LoadingMore = true;
		try
		{
			Append(await ReadPageAsync(new ListPage(_next, PageSize)));
			OnPropertyChanged(nameof(Items));
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (Exception)
		{
			// The rows already shown stay; scrolling again retries.
		}
		finally
		{
			LoadingMore = false;
		}
	}

	private async Task<Page<object>> ReadPageAsync(ListPage page)
	{
		if (View == Ledger.Recurring)
		{
			var schedules = await api.ListSchedulesPageAsync(page);
			return new Page<object>([.. schedules.Items], schedules.Next);
		}

		var payments = await api.ListPaymentsPageAsync(StatusOf(View), page);
		return new Page<object>([.. payments.Items], payments.Next);
	}

	private void Append(Page<object> page)
	{
		foreach (var item in page.Items)
		{
			Items.Add(item);
		}
		_next = page.Next;
		HasMore = _next is not null;
	}
}
