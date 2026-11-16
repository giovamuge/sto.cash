using StoCash.Domain.Payments;
using StoCash.Domain.Schedules;

namespace StoCash.Mobile.Ui.Localization;

/// <summary>
/// How a state reads, for the ledger. Every line of every list asks, so the
/// catalogue key is a constant per state rather than a string built — and an
/// enum name looked up — once per row. A state added later still reads, by
/// the slower route, until it is listed here.
/// </summary>
internal static class StatusText
{
	public static string Of(PaymentStatus status) =>
		Strings.Web(
			status switch
			{
				PaymentStatus.Pending => "payments.statusLabel.Pending",
				PaymentStatus.Paid => "payments.statusLabel.Paid",
				PaymentStatus.Failed => "payments.statusLabel.Failed",
				PaymentStatus.Expired => "payments.statusLabel.Expired",
				PaymentStatus.NeedsReview => "payments.statusLabel.NeedsReview",
				_ => $"payments.statusLabel.{status}",
			}
		);

	public static string Of(ScheduleStatus status) =>
		Strings.Web(
			status switch
			{
				ScheduleStatus.Active => "recurring.status.Active",
				ScheduleStatus.Paused => "recurring.status.Paused",
				ScheduleStatus.Ended => "recurring.status.Ended",
				_ => $"recurring.status.{status}",
			}
		);
}
