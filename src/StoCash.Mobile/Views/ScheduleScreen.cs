using StoCash.Domain.Schedules;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// One recurring request: what it asks for, when next, and every instalment
/// issued so far — each an ordinary request with its own link, opened like
/// any other.
/// </summary>
internal sealed partial class ScheduleScreen(
	RecurringViewModel model,
	Func<PaymentDetailScreen> detail
) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 28,
		Padding = new Thickness(Theme.Metric.Gutter, 8, Theme.Metric.Gutter, 32),
	};

	internal Guid ScheduleId { get; set; }

	internal bool JustCreated { get; set; }

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadAsync(ScheduleId);
		Render();
	}

	protected override View Build() => new ScrollView { Content = _page };

	private void Render()
	{
		_page.Children.Clear();
		if (model.Error is { } error)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		if (model.Schedule is not { } schedule)
		{
			return;
		}

		Title = schedule.Description ?? Strings.Web("recurring.untitled");
		_page.Children.Add(Summary(schedule));

		if (JustCreated)
		{
			_page.Children.Add(
				Notices.Success(
					model.Occurrences.Count > 0
						? Strings.Web("recurring.createdIssued")
						: Strings.Web(
							"recurring.createdLater",
							("date", Money.Date(schedule.NextDueDate ?? schedule.FirstDueDate))
						)
				)
			);
		}

		_page.Children.Add(Plan(schedule));
		if (schedule.Status != ScheduleStatus.Ended)
		{
			_page.Children.Add(Actions(schedule.Status == ScheduleStatus.Active));
		}

		if (model.Occurrences.Count > 0)
		{
			_page.Children.Add(
				Rows.Group(
					Strings.Web("payments.ledgerTitle"),
					null,
					[.. model.Occurrences.Select(Occurrence)]
				)
			);
		}
	}

	private View Actions(bool active) =>
		Rows.Group(
			null,
			null,
			Rows.Action(
				Strings.Web(active ? "recurring.pause" : "recurring.resume"),
				() => _ = ChangeAsync(active ? ScheduleChange.Pause : ScheduleChange.Resume)
			),
			Rows.Action(Strings.Web("recurring.end"), () => _ = EndAsync(), destructive: true)
		);

	private View Occurrence(Client.Contracts.PaymentResponse payment) =>
		Rows.Row(
			payment.DueDate is { } due ? Money.Date(due) : Money.DateTime(payment.CreatedAt),
			Money.Format(payment.Amount, payment.Currency),
			trailing: StatusBadge.For(payment.Status),
			tapped: () =>
			{
				var screen = detail();
				screen.PaymentId = payment.Id;
				_ = Nav.PushAsync(this, Chrome.Detail(screen));
			}
		);

	private async Task ChangeAsync(ScheduleChange change)
	{
		await model.ChangeAsync(change);
		Render();
	}

	private async Task EndAsync()
	{
		var end = Strings.Web("recurring.end");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("recurring.endConfirm"),
			Strings.Web("recurring.keep"),
			end
		);
		if (choice == end)
		{
			await ChangeAsync(ScheduleChange.End);
		}
	}
}
