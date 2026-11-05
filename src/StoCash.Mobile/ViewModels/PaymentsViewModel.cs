using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Domain.Notifications;
using StoCash.Domain.Payments;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>What the ledger is showing: one of the filters, or the review queue.</summary>
internal enum Ledger
{
	All,
	Pending,
	Paid,
	Recurring,
	Review,
}

internal sealed partial class PaymentsViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	/// <summary>Rows per page: more than a screen, few enough to draw at once.</summary>
	internal const int PageSize = 30;

	/// <summary>
	/// Payments, or — under the Recurring filter — the recurring requests
	/// themselves: one list, two kinds of row, loaded a page at a time as the
	/// list is scrolled. A collection rather than a list replaced whole, so a
	/// new page adds its rows and draws nothing already on screen; and a visit
	/// that finds the same first page keeps every page already loaded.
	/// </summary>
	public ObservableCollection<object> Items { get; } = [];

	/// <summary>Whether the server may have more rows after the last page read.</summary>
	public bool HasMore { get; private set; }

	/// <summary>Where the page after the last one read starts; null on the last page.</summary>
	private string? _next;

	/// <summary>A next page is on its way; the list shows a spinner at its end.</summary>
	[ObservableProperty]
	public partial bool LoadingMore { get; set; }

	/// <summary>Payments waiting on a person, whatever filter is showing.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasReview))]
	[NotifyPropertyChangedFor(nameof(ReviewBanner))]
	public partial int ReviewCount { get; set; }

	public bool HasReview => ReviewCount > 0;

	public string ReviewBanner =>
		Ui.Localization.Strings.Web("payments.reviewBanner", ("count", ReviewCount));

	/// <summary>A read is in flight, whoever started it. Never drawn: the pull draws its own spinner.</summary>
	public bool Busy { get; private set; }

	/// <summary>
	/// The first-run checklist, or null once there is a request to show. Only
	/// read while the ledger is empty, so an established owner pays nothing
	/// for it.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanCreate))]
	public partial Setup? Setup { get; set; }

	/// <summary>A request needs an account to be paid into; until then the checklist leads.</summary>
	public bool CanCreate => Setup is null || Setup.HasAccount;

	/// <summary>
	/// The filter is part of the read rather than a client-side slice, so a
	/// long ledger does not travel over the network to be thrown away.
	/// </summary>
	[ObservableProperty]
	public partial Ledger View { get; set; }

	[ObservableProperty]
	public partial string? Error { get; set; }

	[RelayCommand]
	internal async Task ShowAsync(Ledger view)
	{
		View = view;
		await RefreshAsync();
	}

	internal async Task RefreshAsync()
	{
		if (Busy)
		{
			return;
		}

		Busy = true;
		Error = null;

		try
		{
			// Independent reads, in flight together.
			var first = new ListPage(null, PageSize);
			var page = ReadPageAsync(first);
			var summary = api.GetSummaryAsync();
			await Task.WhenAll(page, summary);

			var items = await page;
			ReviewCount = (await summary).NeedingReview;
			Setup = View == Ledger.All && items.Items.Count == 0 ? await ReadSetupAsync() : null;
			if (!StartsWith(Items, items.Items, items.Next is null))
			{
				Items.Clear();
				Append(items);
			}
			OnPropertyChanged(nameof(Items));
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			// The session finally aged out. Sending the user back to sign in is
			// the only useful answer; an empty ledger would look like no
			// payments rather than like no session.
			await flow.LeftAsync();
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
		catch (Exception)
		{
			Error = Strings.Get(Strings.CommonGenericError);
		}
		finally
		{
			Busy = false;
		}
	}
}

/// <summary>Where a new owner stands on the way to their first request.</summary>
internal sealed record Setup(bool HasAccount, bool HasDetection);
