using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>Chasing the payment, and what happened on its link.</summary>
internal sealed partial class PaymentDetailScreen
{
	/// <summary>
	/// When it falls due, which emails have gone out, and the one thing only
	/// the owner can do — say it was paid in a way nothing could see.
	/// </summary>
	private View Collection(PaymentResponse payment)
	{
		var body = new VerticalStackLayout { Spacing = 10 };

		if (payment.DueDate is { } due)
		{
			body.Children.Add(
				Forms.Note($"{Strings.Web("collection.dueDate")}: {Money.Date(due)}")
			);
		}

		if (payment.ScheduleId is { } scheduleId)
		{
			body.Children.Add(
				Buttons.Outline(
					$"↻ {Strings.Web("collection.partOfSchedule")}",
					new Command(async () =>
					{
						var screen = schedule();
						screen.ScheduleId = scheduleId;
						await Navigation.PushAsync(Chrome.Detail(screen));
					})
				)
			);
		}

		body.Children.Add(
			Forms.Note(
				payment is { RemindersEnabled: true, PayerEmail: { } email }
					? Strings.Web("collection.remindersOn", ("email", email))
					: Strings.Web("collection.remindersOff")
			)
		);

		foreach (var notice in model.Notices)
		{
			body.Children.Add(
				Forms.Note(
					$"• {Strings.Web($"collection.kind.{notice.Kind}")} — {Money.DateTime(notice.SentAt)}"
				)
			);
		}

		if (payment.Status is PaymentStatus.Pending or PaymentStatus.NeedsReview)
		{
			body.Children.Add(
				Confirm.Build(
					Strings.Web("collection.markPaid"),
					Strings.Web("collection.markPaidConfirm"),
					Strings.Web("collection.keep"),
					async () =>
					{
						await model.MarkPaidAsync();
						Render();
					}
				)
			);
		}

		return Surfaces.Section(Strings.Web("collection.title"), body);
	}

	private View Activity()
	{
		var body = new VerticalStackLayout { Spacing = 6 };
		body.Children.Add(Forms.Note(Strings.Web("activity.hint")));
		if (model.Activity.Count == 0)
		{
			body.Children.Add(Forms.Note(Strings.Web("activity.empty")));
		}

		foreach (var entry in model.Activity)
		{
			var method = entry.Method is { } used ? $" · {Strings.Web($"activity.{used}")}" : "";
			body.Children.Add(
				Forms.Note(
					$"• {Strings.Web($"activity.{entry.Kind}")}{method} — {Money.DateTime(entry.OccurredAt)}"
				)
			);
		}

		return Surfaces.Section(Strings.Web("activity.title"), body);
	}
}
