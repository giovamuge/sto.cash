using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>The facts of a request, chasing it, and what happened on its link — as grouped rows.</summary>
internal sealed partial class PaymentDetailScreen
{
	/// <summary>The reference to put in the transfer, and the request's dates.</summary>
	private View Details(PaymentResponse payment) =>
		Rows.Group(
			null,
			Strings.Web("payments.tokenInstructions"),
			Rows.Value(
				Strings.Web("payments.token"),
				payment.Token,
				() => _ = Clipboard.Default.SetTextAsync(payment.Token),
				mono: true
			),
			payment.ScheduleId is { } scheduleId
				? Rows.Row(
					Strings.Web("collection.partOfSchedule"),
					tapped: () =>
					{
						var screen = schedule();
						screen.ScheduleId = scheduleId;
						_ = Nav.PushAsync(this, Chrome.Detail(screen));
					}
				)
				: null,
			payment.DueDate is { } due
				? Rows.Value(
					Typography.Sentence(Strings.Web("collection.dueDate")),
					Money.Date(due)
				)
				: null,
			Rows.Value(Strings.Web("payments.created"), Money.DateTime(payment.CreatedAt)),
			payment.PaidAt is { } paid
				? Rows.Value(Strings.Web("payments.paidAt"), Money.DateTime(paid))
				: Rows.Value(Strings.Web("payments.expires"), Money.DateTime(payment.ExpiresAt)),
			payment.Evidence is { } evidence
				? Rows.Value(
					Strings.Web("payments.evidence"),
					Strings.Web($"payments.evidence{evidence}")
				)
				: null
		);

	/// <summary>
	/// Which emails have gone out, and the one thing only the owner can do —
	/// say it was paid in a way nothing could see.
	/// </summary>
	private View Collection(PaymentResponse payment)
	{
		var open = payment.Status is PaymentStatus.Pending or PaymentStatus.NeedsReview;
		return Rows.Group(
			Strings.Web("collection.title"),
			payment is { RemindersEnabled: true, PayerEmail: { } email }
				? Strings.Web("collection.remindersOn", ("email", email))
				: Strings.Web("collection.remindersOff"),
			[
				.. model.Notices.Select(notice =>
					Rows.Row(
						Strings.Web($"collection.kind.{notice.Kind}"),
						Money.DateTime(notice.SentAt)
					)
				),
				open
					? Rows.Action(Strings.Web("collection.markPaid"), () => _ = MarkPaidAsync())
					: null,
			]
		);
	}

	private async Task MarkPaidAsync()
	{
		var paid = Strings.Web("collection.markPaid");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("collection.markPaidConfirm"),
			Strings.Web("common.cancel"),
			null,
			paid
		);
		if (choice != paid)
		{
			return;
		}

		await model.MarkPaidAsync();
		Render();
	}

	private View Activity() =>
		Rows.Group(
			Strings.Web("activity.title"),
			Strings.Web("activity.hint"),
			model.Activity.Count == 0
				? [Rows.Row(Strings.Web("activity.empty"), titleColor: Theme.Role.Secondary)]
				:
				[
					.. model.Activity.Select(entry =>
						Rows.Row(
							Strings.Web($"activity.{entry.Kind}")
								+ (
									entry.Method is { } used
										? $" · {Strings.Web($"activity.{used}")}"
										: ""
								),
							Money.DateTime(entry.OccurredAt)
						)
					),
				]
		);
}
