using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace StoCash.Worker.Tests;

/// <summary>
/// The worker's own registrations, resolved for real: a dependency only the
/// API registers would otherwise stop every run at startup.
/// </summary>
public sealed class WorkerCompositionTests
{
	[Theory]
	[InlineData(typeof(IngestionJob))]
	[InlineData(typeof(CollectionJob))]
	[InlineData(typeof(BankSyncJob))]
	[InlineData(typeof(PlanJob))]
	[InlineData(typeof(BackupJob))]
	public void Every_job_can_be_built(Type job)
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection([new("ConnectionStrings:Default", "Data Source=:memory:")])
			.Build();
		using var provider = new ServiceCollection()
			.AddLogging()
			.AddSingleton(TimeProvider.System)
			.AddSingleton<IConfiguration>(configuration)
			.AddStoCashWorker(configuration)
			.BuildServiceProvider(validateScopes: true);
		using var scope = provider.CreateScope();

		Assert.NotNull(scope.ServiceProvider.GetRequiredService(job));
	}
}
