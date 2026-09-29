using StoCash.Domain.Payments;

namespace StoCash.Application.Configuration;

/// <summary>
/// When reminders and overdue notices go out, and how far ahead a recurring
/// instalment is issued. Read by the collection job only.
/// </summary>
public sealed class CollectionOptions
{
	public const string SectionName = "Collections";

	public int RemindDaysBefore { get; set; } = CollectionRules.Default.RemindDaysBefore;

	public int OverdueEveryDays { get; set; } = CollectionRules.Default.OverdueEveryDays;

	public int MaxOverdue { get; set; } = CollectionRules.Default.MaxOverdue;

	/// <summary>
	/// How many days before its due date an instalment is created and its
	/// request emailed — long enough to plan a transfer, short enough that
	/// next month's rent does not arrive in this month's inbox.
	/// </summary>
	public int IssueDaysBefore { get; set; } = 5;

	/// <summary>
	/// The most notices one run sends. A backlog after downtime drains over a
	/// few runs instead of bursting at the mail server.
	/// </summary>
	public int MaxNoticesPerRun { get; set; } = 200;

	public CollectionRules ToRules() => new(RemindDaysBefore, OverdueEveryDays, MaxOverdue);
}
