using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.ViewModels;

/// <summary>The ledger a page at a time, as the list is scrolled.</summary>
internal sealed partial class PaymentsViewModel
{
	/// <summary>The next page, when the list is scrolled near its end. Overlapping calls do nothing.</summary>
	internal async Task LoadMoreAsync()
	{
		if (!HasMore || LoadingMore || Busy)
		{
			return;
		}

		LoadingMore = true;
		try
		{
			Append(await ReadPageAsync(new ListPage(Items.Count, PageSize)));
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

	private async Task<IReadOnlyList<object>> ReadPageAsync(ListPage page) =>
		View == Ledger.Recurring
			? await api.ListSchedulesAsync(page)
			: await api.ListPaymentsAsync(StatusOf(View), page);

	private void Append(IReadOnlyList<object> page)
	{
		foreach (var item in page)
		{
			Items.Add(item);
		}
		HasMore = page.Count == PageSize;
	}
}
