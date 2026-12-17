using System.Globalization;
using Microsoft.Extensions.Logging;
using StoCash.Application.Plans;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Worker;

/// <summary>
/// The operator's record of a yearly Pro transfer:
/// <c>stocash-worker plan &lt;email&gt; &lt;yyyy-mm-dd|free&gt;</c>. Pro lasts
/// through the date given (UTC); <c>free</c> ends it now. Run by hand, once the
/// transfer has arrived — sto.cash never charges anybody by itself.
/// </summary>
public sealed class PlanJob(UserStore users, PlanService plans, ILogger<PlanJob> logger)
{
	public async Task<WorkerExitCode> RunAsync(
		IReadOnlyList<string> args,
		CancellationToken cancellationToken = default
	)
	{
		if (args is not [var email, var until] || !TryParseUntil(until, out var proUntil))
		{
			logger.LogError("Usage: plan <email> <yyyy-mm-dd|free>");
			return WorkerExitCode.InvalidArguments;
		}

		var user = await users.FindByEmailAsync(email, cancellationToken);
		if (user is null || user.IsGuest)
		{
			logger.LogError("No registered account with that address");
			return WorkerExitCode.InvalidArguments;
		}

		await plans.SetProUntilAsync(user.Id, proUntil, cancellationToken);
		logger.LogInformation(
			"Account {UserId} is on {Plan}",
			user.Id,
			proUntil is { } end ? $"Pro until {end:yyyy-MM-dd HH:mm} UTC" : "Free"
		);
		return WorkerExitCode.Success;
	}

	/// <summary>The end of the given day, so Pro covers all of it.</summary>
	public static bool TryParseUntil(string value, out DateTimeOffset? proUntil)
	{
		proUntil = null;
		if (string.Equals(value, "free", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}

		if (
			!DateOnly.TryParseExact(
				value,
				"yyyy-MM-dd",
				CultureInfo.InvariantCulture,
				DateTimeStyles.None,
				out var day
			)
		)
		{
			return false;
		}

		proUntil = new DateTimeOffset(day.AddDays(1), TimeOnly.MinValue, TimeSpan.Zero);
		return true;
	}
}
