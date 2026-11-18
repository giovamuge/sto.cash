using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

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
		services.AddDbContext<StoCashDbContext>(options =>
			options.UseSqlite(connectionString).AddInterceptors(RowVersionInterceptor.Instance)
		);

		// The identity tables are reached through plain ADO.NET rather than
		// EF Core, so that path carries no reflection into a Native AOT build.
		// The factory is a singleton because it holds only the connection
		// string; the stores are scoped to match the rest of the request.
		ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
		services.AddSingleton(new SqliteConnectionFactory(connectionString));
		services.AddScoped<UserStore>();
		services.AddScoped<ExternalLoginStore>();
		services.AddScoped<UserSessionStore>();
		services.AddScoped<ApiClientStore>();
		services.AddScoped<EmailVerificationTokenStore>();
		services.AddScoped<PasswordResetTokenStore>();
		services.AddScoped<AppSignInHandoffStore>();
		services.AddScoped<OAuthAuthorizationStateStore>();

		// How far each watched folder has been read; scoped because it touches the DbContext.
		services.AddScoped<MailboxCheckpointStore>();

		// Only the worker's `backup` job resolves it; the API never copies the
		// database it is serving.
		services.AddScoped<DatabaseBackup>();

		return services;
	}
}
