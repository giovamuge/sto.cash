using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Configuration;
using StoCash.Application.Plans;

namespace StoCash.Application.DependencyInjection;

public static partial class ApplicationServiceCollectionExtensions
{
	private static IServiceCollection AddPlans(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services.AddOptions<PlanOptions>().Bind(configuration.GetSection(PlanOptions.SectionName));
		services.AddScoped<PlanService>();
		return services;
	}
}
