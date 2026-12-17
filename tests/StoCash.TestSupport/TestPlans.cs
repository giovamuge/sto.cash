using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Plans;

namespace StoCash.TestSupport;

/// <summary>Plans for tests that need the service but are not about plans.</summary>
public static class TestPlans
{
	public static PlanService Service(
		StoCashDbContext dbContext,
		TimeProvider timeProvider,
		DeploymentMode mode = DeploymentMode.Cloud,
		string? upgradeUrl = null
	) =>
		new(
			dbContext,
			timeProvider,
			Options.Create(new DeploymentOptions { Mode = mode }),
			Options.Create(new PlanOptions { UpgradeUrl = upgradeUrl })
		);
}
