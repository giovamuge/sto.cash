using System.Runtime.InteropServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StoCash.Application.DependencyInjection;
using StoCash.Email.DependencyInjection;
using StoCash.Infrastructure.Configuration;
using StoCash.Infrastructure.DependencyInjection;
using StoCash.Infrastructure.Persistence;
using StoCash.Worker;

// A one-shot process: build, run the job once, exit with a meaningful code.
// There is no host to keep running, no timer and no delay loop — the schedule
// belongs to the systemd timer that starts this container (see deploy/).
DotEnvLoader.Load();

using var lifetime = new CancellationTokenSource();

// SIGTERM (systemd stop, `docker stop`) and SIGINT (Ctrl+C) both mean "wind
// down now". The run is abandoned without advancing the mailbox checkpoint, so
// nothing is half-consumed and the next run repeats the same work.
//
// Registered through PosixSignalRegistration rather than ProcessExit: the
// latter fires during shutdown, after `lifetime` has already been disposed,
// which turns a clean exit into an ObjectDisposedException crash. These
// registrations are disposed before `lifetime` (reverse declaration order),
// so no handler can outlive the source it cancels.
using var sigterm = PosixSignalRegistration.Create(
	PosixSignal.SIGTERM,
	context =>
	{
		context.Cancel = true;
		lifetime.Cancel();
	}
);

using var sigint = PosixSignalRegistration.Create(
	PosixSignal.SIGINT,
	context =>
	{
		context.Cancel = true;
		lifetime.Cancel();
	}
);

try
{
	var builder = Host.CreateApplicationBuilder(args);

	// Plain stdout: Docker forwards it to the systemd unit, systemd to
	// journald, so `journalctl -u stocash-worker.service` shows these lines
	// with no logging infrastructure in between.
	//
	// journald already stamps every entry with a timestamp and the unit name,
	// so the writer adds neither. SingleLine stays off deliberately: it would
	// flatten a stack trace onto one unreadable line, which is precisely the
	// output an operator needs most.
	builder.Logging.ClearProviders();
	builder.Logging.AddSimpleConsole(options =>
	{
		options.SingleLine = false;
		options.TimestampFormat = null;
	});

	builder.Services.AddSingleton(TimeProvider.System);
	builder.Services.AddStoCashInfrastructure(builder.Configuration.GetConnectionString("Default"));
	builder.Services.AddStoCashApplication(builder.Configuration);
	builder.Services.AddStoCashEmail(builder.Configuration);
	builder.Services.AddScoped<IngestionJob>();
	builder.Services.AddScoped<CollectionJob>();
	builder.Services.AddScoped<BackupJob>();
	builder.Services.Configure<DatabaseBackupOptions>(
		builder.Configuration.GetSection(DatabaseBackupOptions.SectionName)
	);

	using var host = builder.Build();

	// The worker deliberately does not migrate: the API owns the schema, so a
	// scheduled run can never race a deployment.
	using var scope = host.Services.CreateScope();

	// One image, three jobs: `collect` sends reminders and issues instalments,
	// `backup` copies the database, anything else (and no argument, as
	// before) reads the mailbox.
	var services = scope.ServiceProvider;
	return args switch
	{
		["collect", ..] => (int)
			await services.GetRequiredService<CollectionJob>().RunAsync(lifetime.Token),
		["backup", ..] => (int)
			await services.GetRequiredService<BackupJob>().RunAsync(lifetime.Token),
		_ => (int)await services.GetRequiredService<IngestionJob>().RunAsync(lifetime.Token),
	};
}
catch (Exception ex)
{
	// Startup faults never reach IngestionJob's handler, so they are reported
	// here rather than surfacing as an opaque unhandled-exception crash.
	Console.Error.WriteLine($"Worker failed to start: {ex}");
	return (int)WorkerExitCode.StartupError;
}
