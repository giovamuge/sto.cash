using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Email.Configuration;

namespace StoCash.Email.Ingestion;

/// <summary>
/// Drives the polling schedule: every tick, fetch whatever is new and hand
/// each message to <see cref="EmailIngestionPipeline"/>. Disabled unless
/// Email:Imap:Enabled is set. A cycle failure (e.g. a transient connection
/// error) is logged and retried on the next tick rather than stopping the
/// service.
/// </summary>
public sealed class EmailIngestionHostedService(
	IServiceScopeFactory scopeFactory,
	IOptions<ImapReceiverOptions> options,
	ILogger<EmailIngestionHostedService> logger
) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		var settings = options.Value;
		if (!settings.Enabled)
		{
			logger.LogInformation(
				"Email ingestion is disabled (Email:Imap:Enabled=false); not polling {Host}",
				settings.Host
			);
			return;
		}

		logger.LogInformation(
			"Email ingestion starting: polling {Host} every {PollingInterval}",
			settings.Host,
			settings.PollingInterval
		);

		using var timer = new PeriodicTimer(settings.PollingInterval);
		do
		{
			await RunCycleAsync(stoppingToken);
		} while (await timer.WaitForNextTickAsync(stoppingToken));
	}

	private async Task RunCycleAsync(CancellationToken cancellationToken)
	{
		try
		{
			using var scope = scopeFactory.CreateScope();
			var provider = scope.ServiceProvider;

			var receiver = provider.GetRequiredService<IMailboxEmailReceiver>();
			var messages = await ReceiveWithTimeoutAsync(receiver, cancellationToken);
			if (messages is null)
			{
				return;
			}

			logger.LogInformation(
				"Email ingestion cycle: {MessageCount} new message(s)",
				messages.Count
			);

			if (messages.Count == 0)
			{
				return;
			}

			var sourceResolver = provider.GetRequiredService<NotificationSourceResolver>();
			var pipeline = provider.GetRequiredService<EmailIngestionPipeline>();
			var sources = await sourceResolver.LoadSourcesAsync(cancellationToken);

			foreach (var message in messages)
			{
				await pipeline.ProcessAsync(message, sources, cancellationToken);
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Email ingestion cycle failed");
		}
	}

	/// <summary>
	/// Returns null when the cycle timed out, so the caller skips this tick.
	/// The timeout guards against a stalled IMAP connection hanging the whole
	/// background service indefinitely.
	/// </summary>
	private async Task<IReadOnlyList<EmailMessage>?> ReceiveWithTimeoutAsync(
		IMailboxEmailReceiver receiver,
		CancellationToken cancellationToken
	)
	{
		var cycleTimeout = options.Value.CycleTimeout;

		using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(
			cancellationToken
		);
		timeoutSource.CancelAfter(cycleTimeout);

		try
		{
			return await receiver.ReceiveNewMessagesAsync(timeoutSource.Token);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			logger.LogWarning(
				"Email ingestion cycle timed out after {CycleTimeout} (e.g. a stalled IMAP "
					+ "connection); will retry on the next tick",
				cycleTimeout
			);
			return null;
		}
	}
}
