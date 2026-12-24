using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Banking.Configuration;
using StoCash.Banking.EnableBanking;

namespace StoCash.Banking.DependencyInjection;

/// <summary>Binds <see cref="IBankFeed"/> to Enable Banking.</summary>
public static class BankingServiceCollectionExtensions
{
	public static IServiceCollection AddStoCashBanking(
		this IServiceCollection services,
		IConfiguration configuration
	)
	{
		services
			.AddOptions<EnableBankingOptions>()
			.Bind(configuration.GetSection(EnableBankingOptions.SectionName))
			.Validate(
				o =>
					o.ApplicationId.Length == 0
					|| o.PrivateKey.Length > 0
					|| o.PrivateKeyPath.Length > 0,
				"EnableBanking:ApplicationId is set but no PrivateKey or PrivateKeyPath."
			)
			.ValidateOnStart();

		services.AddSingleton<RequestSigner>();
		services
			.AddHttpClient<IBankFeed, EnableBankingClient>()
			.ConfigureHttpClient(
				(provider, client) =>
				{
					var settings = provider
						.GetRequiredService<IOptions<EnableBankingOptions>>()
						.Value;
					client.BaseAddress = new Uri(settings.ApiBase.TrimEnd('/') + "/");
					// Banks answer slowly; fine's limit.
					client.Timeout = TimeSpan.FromSeconds(90);
					client.DefaultRequestHeaders.UserAgent.ParseAdd("StoCash");
				}
			);
		return services;
	}
}
