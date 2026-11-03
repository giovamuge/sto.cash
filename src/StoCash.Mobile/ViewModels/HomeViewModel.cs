using StoCash.Domain.Notifications;
using StoCash.Domain.Payments;
using StoCash.Domain.Schedules;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>An amount in one currency, with how many requests make it up.</summary>
internal readonly record struct Sum(decimal Amount, string Currency, int Count);

/// <summary>
/// Where things stand, for the home screen: the accounts, what is still to
/// collect and what came in over the last thirty days, the latest requests,
/// the recurring ones, and the owner's public link. All of it read in one go,
/// the reads in flight together.
/// </summary>
internal sealed partial class HomeViewModel(
	StoCashApiClient api,
	ISessionFlow flow,
	PublicLinks links,
	TimeProvider clock
)
{
	private const int RecentCount = 5;
	private const int RecurringCount = 3;

	public IReadOnlyList<PayoutAccountResponse> Accounts { get; private set; } = [];
	public IReadOnlyList<PaymentResponse> Recent { get; private set; } = [];
	public IReadOnlyList<ScheduleResponse> Recurring { get; private set; } = [];
	public Sum ToCollect { get; private set; }
	public Sum Collected { get; private set; }
	public int ReviewCount { get; private set; }
	public string? ProfileLink { get; private set; }

	/// <summary>The first name, for the greeting.</summary>
	public string? OwnerName { get; private set; }
	public bool Failed { get; private set; }

	private IReadOnlyList<PaymentResponse> _payments = [];
	private IReadOnlyList<NotificationSourceResponse> _sources = [];
	private IReadOnlyList<ConnectedMailboxResponse> _mailboxes = [];

	/// <summary>
	/// Raised when a read brought something new — not on every read: coming
	/// back to Home with nothing changed redraws nothing.
	/// </summary>
	public event Action? Changed;

	/// <summary>What the last drawn state was, to tell a new one from the same again.</summary>
	private State? _drawn;

	internal async Task RefreshAsync()
	{
		var failed = Failed;
		Failed = false;
		try
		{
			var accounts = api.ListPayoutAccountsAsync();
			var sources = api.ListSourcesAsync();
			var mailboxes = api.ListMailboxesAsync();
			var payments = api.ListPaymentsAsync(null);
			var schedules = api.ListSchedulesAsync();
			var profile = api.GetProfileAsync();
			var me = api.MeAsync();
			await Task.WhenAll(accounts, sources, mailboxes, payments, schedules, profile, me);
			OwnerName = (await me)
				.DisplayName?.Split(' ', StringSplitOptions.RemoveEmptyEntries)
				.FirstOrDefault();

			Accounts = await accounts;
			_sources = await sources;
			_mailboxes = await mailboxes;
			_payments = await payments;
			Recent =
			[
				.. _payments.OrderByDescending(payment => payment.CreatedAt).Take(RecentCount),
			];
			Recurring =
			[
				.. (await schedules)
					.Where(schedule => schedule.Status != ScheduleStatus.Ended)
					.Take(RecurringCount),
			];
			ReviewCount = _payments.Count(payment => payment.Status == PaymentStatus.NeedsReview);
			ToCollect = Total(_payments.Where(payment => payment.Status == PaymentStatus.Pending));
			var since = clock.GetUtcNow().AddDays(-30);
			Collected = Total(
				_payments.Where(payment =>
					payment.Status == PaymentStatus.Paid && payment.PaidAt >= since
				)
			);
			ProfileLink = await profile is { IsPublished: true } published
				? links.Profile(published.Slug)
				: null;
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
			return;
		}
		catch (Exception)
		{
			Failed = true;
		}

		var state = Snapshot();
		if (_drawn is not null && Failed == failed && Same(_drawn, state))
		{
			return;
		}

		_drawn = state;
		Changed?.Invoke();
	}

	/// <summary>Whether payments into the account are noticed on their own; null when not watched.</summary>
	public BankStatus? DetectionFor(Guid accountId) =>
		Accounts.FirstOrDefault(account => account.Id == accountId) is { } account
			? BankStatuses.For(account, _sources, _mailboxes)
			: null;

	/// <summary>
	/// The total in the currency most of the requests use; requests are almost
	/// always in one, and adding euros to francs would be a number nobody owes.
	/// </summary>
	private static Sum Total(IEnumerable<PaymentResponse> payments)
	{
		var main = payments
			.GroupBy(payment => payment.Currency)
			.OrderByDescending(group => group.Count())
			.FirstOrDefault();
		return main is null
			? new Sum(0, "EUR", 0)
			: new Sum(main.Sum(payment => payment.Amount), main.Key, main.Count());
	}
}
