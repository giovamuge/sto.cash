using StoCash.Domain.Notifications;
using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.ViewModels;

/// <summary>How a filter becomes a read, and a new owner's setup.</summary>
internal sealed partial class PaymentsViewModel
{
	private static PaymentStatus? StatusOf(Ledger view) =>
		view switch
		{
			Ledger.Pending => PaymentStatus.Pending,
			Ledger.Paid => PaymentStatus.Paid,
			Ledger.Review => PaymentStatus.NeedsReview,
			_ => null,
		};

	/// <summary>
	/// Whether the rows shown still begin with the first page just read —
	/// records compare by value, so an unchanged row is an equal one. A short
	/// first page that is also the last (<paramref name="whole"/>) must match
	/// the rows shown exactly.
	/// </summary>
	private static bool StartsWith(IList<object> shown, IReadOnlyList<object> first, bool whole)
	{
		if (shown.Count < first.Count || (whole && shown.Count != first.Count))
		{
			return false;
		}

		for (var index = 0; index < first.Count; index++)
		{
			if (!Equals(shown[index], first[index]))
			{
				return false;
			}
		}
		return true;
	}

	private async Task<Setup> ReadSetupAsync()
	{
		var accounts = api.ListPayoutAccountsAsync();
		var sources = api.ListSourcesAsync();
		await Task.WhenAll(accounts, sources);
		return new Setup(
			(await accounts).Count > 0,
			(await sources).Any(source => source.State == EmailConnectionState.Connected)
		);
	}
}
