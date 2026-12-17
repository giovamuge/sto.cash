using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Application.Plans;

namespace StoCash.Api.Endpoints;

public static partial class DevelopmentEndpoints
{
	/// <summary>
	/// Puts the caller on Pro for a year without the operator's command, so a
	/// scripted run can go past Free's limits. Development only.
	/// </summary>
	private static async Task<IResult> ProForAYearAsync(
		ClaimsPrincipal principal,
		PlanService plans,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		await plans.SetProUntilAsync(
			principal.RequireUserId(),
			timeProvider.GetUtcNow().AddYears(1),
			cancellationToken
		);
		return TypedResults.NoContent();
	}
}
