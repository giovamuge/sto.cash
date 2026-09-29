namespace StoCash.Domain.Schedules;

public enum ScheduleStatus
{
	Active = 0,

	/// <summary>Generates nothing until resumed; occurrences missed meanwhile are skipped.</summary>
	Paused = 1,

	/// <summary>Cancelled by the owner or past its last occurrence. Final.</summary>
	Ended = 2,
}
