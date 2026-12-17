using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Banking;
using StoCash.Application.Configuration;

namespace StoCash.Application.DependencyInjection;

/// <summary>The bank feed's services; its adapter (IBankFeed) is registered by StoCash.Banking.</summary>
public static partial class ApplicationServiceCollectionExtensions
{
	private static IServiceCollection AddBanking(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services
			.AddOptions<BankingOptions>()
			.Bind(configuration.GetSection(BankingOptions.SectionName));

		services.AddScoped<BankConnectionService>();
		services.AddScoped<BankSyncRunner>();
		return services;
	}
}
