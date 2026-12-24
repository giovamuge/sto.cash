using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Endpoints;
using StoCash.Api.Hosting;
using StoCash.Application.DependencyInjection;
using StoCash.Application.Mailboxes;
using StoCash.Banking.DependencyInjection;
using StoCash.Email.DependencyInjection;
using StoCash.Identity.DependencyInjection;
using StoCash.Infrastructure.Configuration;
using StoCash.Infrastructure.DependencyInjection;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddStoCashJson();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddStoCashAuthentication();

builder.Services.AddStoCashEdge(builder.Configuration);
builder.Services.AddStoCashProblems();

// One call per layer: each assembly owns its own registrations.
builder.Services.AddStoCashInfrastructure(builder.Configuration.GetConnectionString("Default"));
builder.Services.AddStoCashApplication(builder.Configuration);
builder.Services.AddStoCashEmail(builder.Configuration);
builder.Services.AddStoCashIdentity(builder.Configuration);
builder.Services.AddStoCashBanking(builder.Configuration);

if (builder.Environment.IsDevelopment())
{
	builder.Services.AddStoCashDevelopmentEmail(builder.Configuration);

	// Swashbuckle reflects over every endpoint and contract; it is a
	// development tool and is neither registered nor mapped anywhere else.
	builder.Services.AddEndpointsApiExplorer();
	builder.Services.AddSwaggerGen();
}

var app = builder.Build();

// The API owns the schema: the worker never migrates, so a scheduled run can
// never race a deployment.
//
// A stop signal during this block ends it between statements rather than
// killing the process mid-migration: the host's own console lifetime is not
// registered until app.Run(), so nothing else would hear it. Each migration is
// transactional, so the database stays at the last one fully applied and the
// next start resumes from there.
const int ExitStoppedDuringStartup = 143; // 128 + SIGTERM, what a signalled process reports
using (var shutdown = new ShutdownSignal())
using (var scope = app.Services.CreateScope())
{
	try
	{
		var db = scope.ServiceProvider.GetRequiredService<StoCashDbContext>();
		var connections = scope.ServiceProvider.GetRequiredService<SqliteConnectionFactory>();
		await StoCashDatabaseInitializer.InitializeAsync(db, connections, shutdown.Token);

		// Mailboxes the migration built out of the old per-source MailboxAddress
		// have no ingest address yet: SQL could not derive one. A no-op once done.
		await scope
			.ServiceProvider.GetRequiredService<IngestAddressBackfill>()
			.RunAsync(shutdown.Token);
	}
	catch (OperationCanceledException) when (shutdown.Token.IsCancellationRequested)
	{
		app.Logger.LogWarning("Stopped while starting up; the next start resumes from here");
		return ExitStoppedDuringStartup;
	}
}

app.UseStoCashProblems();
app.UseStoCashEdge();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthEndpoints();
app.MapPublicPaymentEndpoints();
app.MapPublicProfileEndpoints();
app.MapPublicCodeEndpoints();
app.MapAuthEndpoints();
app.MapAccountEndpoints();
app.MapSummaryEndpoints();
app.MapPlanEndpoints();
app.MapExternalAuthEndpoints();
app.MapApiKeyEndpoints();
app.MapWebhookEndpoints();
app.MapPaymentEndpoints();
app.MapPayoutAccountEndpoints();
app.MapWalletEndpoints();
app.MapProfileEndpoints();
app.MapScheduleEndpoints();
app.MapPaymentCodeEndpoints();
app.MapConnectedMailboxEndpoints();
app.MapBankConnectionEndpoints();
app.MapNotificationSourceEndpoints();
app.MapExtractionTemplateEndpoints();
app.MapIngestionStatusEndpoints();
app.MapInboundEmailEndpoints();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
	app.MapDevelopmentEndpoints(app.Services.GetRequiredService<TimeProvider>());
}

app.Run();
return 0;

public partial class Program;
