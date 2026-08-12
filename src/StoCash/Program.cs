using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Endpoints;
using StoCash.Application.DependencyInjection;
using StoCash.Email.DependencyInjection;
using StoCash.Identity.DependencyInjection;
using StoCash.Infrastructure.Configuration;
using StoCash.Infrastructure.DependencyInjection;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
	options.SerializerOptions.Converters.Add(new JsonStringEnumConverter())
);

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddStoCashAuthentication();

// One call per layer: each assembly owns its own registrations.
builder.Services.AddStoCashInfrastructure(builder.Configuration.GetConnectionString("Default"));
builder.Services.AddStoCashApplication(builder.Configuration);
builder.Services.AddStoCashEmail(builder.Configuration);
builder.Services.AddStoCashIdentity(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// The API owns the schema: the worker never migrates, so a scheduled run can
// never race a deployment.
using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<StoCashDbContext>();
	var connections = scope.ServiceProvider.GetRequiredService<SqliteConnectionFactory>();
	await StoCashDatabaseInitializer.InitializeAsync(db, connections);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapExternalAuthEndpoints();
app.MapApiKeyEndpoints();
app.MapPaymentEndpoints();
app.MapNotificationSourceEndpoints();
app.MapExtractionTemplateEndpoints();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
	app.MapDevelopmentEndpoints(app.Services.GetRequiredService<TimeProvider>());
}

app.Run();

public partial class Program;
