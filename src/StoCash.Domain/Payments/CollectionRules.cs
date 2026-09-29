namespace StoCash.Domain.Payments;

/// <param name="RemindDaysBefore">How many days ahead of the due date the reminder goes.</param>
/// <param name="OverdueEveryDays">The gap between one overdue notice and the next.</param>
/// <param name="MaxOverdue">How many overdue notices before the owner is told instead.</param>
public sealed record CollectionRules(int RemindDaysBefore, int OverdueEveryDays, int MaxOverdue)
{
	public static CollectionRules Default { get; } = new(2, 3, 3);
}
