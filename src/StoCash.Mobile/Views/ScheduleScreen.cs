using StoCash.Domain.Schedules;
using StoCash.Mobile.Client;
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
internal sealed class ScheduleScreen(RecurringViewModel model, Func<PaymentDetailScreen> detail)
	: Screen
{
	private readonly VerticalStackLayout _page = new() { Spacing = 16 };

	protected override string? Heading => Strings.Web("recurring.title");

	internal Guid ScheduleId { get; set; }

	internal bool JustCreated { get; set; }

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadAsync(ScheduleId);
		Render();
	}

	protected override View Build() =>
		new ScrollView
		{
			Content = _page,
			Padding = new Thickness(Forms.Gutter, 12, Forms.Gutter, 32),
		};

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

		_page.Children.Add(
			new VerticalStackLayout
			{
				Spacing = 6,
				Children =
				{
					Surfaces.Title(schedule.Description ?? Strings.Web("recurring.untitled")),
					Forms.Note(
						string.Join(
							" · ",
							new[]
							{
								Money.Format(schedule.Amount, schedule.Currency),
								Strings.Web($"recurring.every.{schedule.Frequency}"),
								schedule.PayerName,
							}.Where(part => part is not null)
						)
					),
					ScheduleText.Badge(schedule.Status),
				},
			}
		);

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

		var plan = new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				Forms.Note(
					$"{Strings.Web("recurring.nextDue")}: {(schedule.NextDueDate is { } next ? Money.Date(next) : "—")}"
				),
				Forms.Note(
					$"{Strings.Web("recurring.progress")}: "
						+ (
							schedule.Occurrences is { } total
								? Strings.Web(
									"recurring.ofTotal",
									("done", schedule.GeneratedCount),
									("total", total)
								)
								: Strings.Web(
									"recurring.openEnded",
									("done", schedule.GeneratedCount)
								)
						)
				),
				Forms.Note(
					schedule.PayerEmail is { } email
						? Strings.Web("recurring.emailsTo", ("email", email))
						: Strings.Web("recurring.emailsOff")
				),
			},
		};

		if (schedule.Status != ScheduleStatus.Ended)
		{
			var active = schedule.Status == ScheduleStatus.Active;
			plan.Children.Add(
				Buttons.Outline(
					Strings.Web(active ? "recurring.pause" : "recurring.resume"),
					new Command(async () =>
					{
						await model.ChangeAsync(
							active ? ScheduleChange.Pause : ScheduleChange.Resume
						);
						Render();
					})
				)
			);
			plan.Children.Add(
				Confirm.Build(
					Strings.Web("recurring.end"),
					Strings.Web("recurring.endConfirm"),
					Strings.Web("recurring.keep"),
					async () =>
					{
						await model.ChangeAsync(ScheduleChange.End);
						Render();
					}
				)
			);
		}

		_page.Children.Add(Surfaces.Section(Strings.Web("recurring.plan"), plan));

		var list = new VerticalStackLayout();
		foreach (var payment in model.Occurrences)
		{
			var row = PaymentRow.Build();
			row.BindingContext = payment;
			row.GestureRecognizers.Add(
				new TapGestureRecognizer
				{
					Command = new Command(async () =>
					{
						var screen = detail();
						screen.PaymentId = payment.Id;
						await Navigation.PushAsync(Chrome.Detail(screen));
					}),
				}
			);
			list.Children.Add(row);
		}

		_page.Children.Add(Surfaces.Section(Strings.Web("payments.ledgerTitle"), list));
	}
}
