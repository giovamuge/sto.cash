namespace StoCash.Application.Plans;

/// <summary>
/// The account's plan does not allow one more of something. An
/// <see cref="ArgumentException"/>, so a use case wrapped in Validated returns
/// it as a refused input with these words, like any other.
/// </summary>
public sealed class PlanLimitException(string message) : ArgumentException(message);
