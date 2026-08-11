namespace StoCash.Application.Configuration;

public sealed class DeploymentOptions
{
	public const string SectionName = "Deployment";

	public DeploymentMode Mode { get; set; } = DeploymentMode.Cloud;
}
