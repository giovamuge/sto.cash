using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Infrastructure.DependencyInjection;

/// <summary>
/// Composition root for the Infrastructure layer. Each assembly owns the
/// registration of its own services, so the host only calls one method per
/// layer and never needs to know which concrete types exist behind it.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
	public static IServiceCollection AddStoCashInfrastructure(
		this IServiceCollection services,
		string? connectionString
	)
	{
		services.AddDbContext<StoCashDbContext>(options => options.UseSqlite(connectionString));

		return services;
	}
}
