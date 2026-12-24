namespace StoCash.Domain.Plans;

/// <summary>
/// What a Cloud account may use. A self-hosted deployment has no plans at all:
/// the operator owns the machine, so nothing is counted there.
/// </summary>
public enum Plan
{
	Free,
	Pro,
}
