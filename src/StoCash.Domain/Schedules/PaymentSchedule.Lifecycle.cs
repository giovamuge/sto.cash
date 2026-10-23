namespace StoCash.Domain.Schedules;

/// <summary>Generating occurrences, and pausing, resuming and ending the schedule.</summary>
public sealed partial class PaymentSchedule
{
	/// <summary>
	/// Hands out the next occurrence when its due date is within
	/// <paramref name="lead"/> of today, so the request reaches the payer a few
	/// days ahead of it. Called in a loop by the job; each call yields at most
	/// one occurrence, and the schedule ends itself after its last.
	/// </summary>
	public bool TryTakeNext(DateOnly today, int lead, out DateOnly dueDate)
	{
		dueDate = default;

		if (Status != ScheduleStatus.Active)
		{
			return false;
		}

		if (Occurrences is { } total && GeneratedCount >= total)
		{
			Status = ScheduleStatus.Ended;
			return false;
		}

		var next = NextDueDate;
		if (next.AddDays(-lead) > today)
		{
			return false;
		}

		dueDate = next;
		GeneratedCount++;

		if (Occurrences is { } last && GeneratedCount >= last)
		{
			Status = ScheduleStatus.Ended;
		}

		return true;
	}

	public bool Pause()
	{
		if (Status != ScheduleStatus.Active)
		{
			return false;
		}

		Status = ScheduleStatus.Paused;
		return true;
	}

	/// <summary>
	/// Resumes from the next occurrence still ahead of today. The ones that fell
	/// due while paused are skipped rather than billed all at once: pausing
	/// means "not those", not "later".
	/// </summary>
	public bool Resume(DateOnly today)
	{
		if (Status != ScheduleStatus.Paused)
		{
			return false;
		}

		while (NextDueDate < today && (Occurrences is null || GeneratedCount < Occurrences))
		{
			GeneratedCount++;
		}

		Status =
			Occurrences is { } total && GeneratedCount >= total
				? ScheduleStatus.Ended
				: ScheduleStatus.Active;
		return true;
	}

	public bool End()
	{
		if (Status == ScheduleStatus.Ended)
		{
			return false;
		}

		Status = ScheduleStatus.Ended;
		return true;
	}
}
