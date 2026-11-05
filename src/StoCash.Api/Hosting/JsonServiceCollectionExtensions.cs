using System.Text.Json.Serialization;

namespace StoCash.Api.Hosting;

public static class JsonServiceCollectionExtensions
{
	/// <summary>
	/// Puts <see cref="StoCashJsonContext"/> first in the HTTP JSON resolver
	/// chain. The reflection resolver stays behind it for what the context does
	/// not list (framework types such as ProblemDetails, development-only
	/// bodies), so a missing contract degrades to reflection instead of failing.
	/// The string enum converter is kept for that fallback: without it an enum
	/// in a type the context does not list would go out as a number.
	/// </summary>
	public static IServiceCollection AddStoCashJson(this IServiceCollection services)
	{
		services.ConfigureHttpJsonOptions(options =>
		{
			options.SerializerOptions.TypeInfoResolverChain.Insert(0, StoCashJsonContext.Default);
			options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
		});
		return services;
	}
}
