namespace StoCash.Api.Hosting;

public static class JsonServiceCollectionExtensions
{
	/// <summary>
	/// Puts <see cref="StoCashJsonContext"/> first in the HTTP JSON resolver
	/// chain. The reflection resolver stays behind it for what the context does
	/// not list (framework types such as ProblemDetails, development-only
	/// bodies), so a missing contract degrades to reflection instead of failing.
	/// </summary>
	public static IServiceCollection AddStoCashJson(this IServiceCollection services)
	{
		services.ConfigureHttpJsonOptions(options =>
			options.SerializerOptions.TypeInfoResolverChain.Insert(0, StoCashJsonContext.Default)
		);
		return services;
	}
}
