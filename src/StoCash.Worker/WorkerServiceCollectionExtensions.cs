using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.DependencyInjection;
using StoCash.Banking.DependencyInjection;
using StoCash.Email.DependencyInjection;
using StoCash.Identity.DependencyInjection;
using StoCash.Infrastructure.DependencyInjection;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Worker;

/// <summary>Everything the worker's jobs are made of, apart from the host's own logging.</summary>
public static class WorkerServiceCollectionExtensions
{
	public static IServiceCollection AddStoCashWorker(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services.AddStoCashInfrastructure(configuration.GetConnectionString("Default"));
		services.AddStoCashApplication(configuration);
		services.AddStoCashEmail(configuration);
		services.AddStoCashBanking(configuration);
		// Reading a Gmail mailbox directly renews its grant at Google.
		services.AddStoCashIdentity(configuration);
		services.AddScoped<IngestionJob>();
		services.AddScoped<CollectionJob>();
		services.AddScoped<BackupJob>();
		services.AddScoped<BankSyncJob>();
		services.AddScoped<PlanJob>();
		services.Configure<DatabaseBackupOptions>(
			configuration.GetSection(DatabaseBackupOptions.SectionName)
		);
		return services;
	}
}
