using Microsoft.Extensions.Logging.Abstractions;
using StoCash.Application.Webhooks;

namespace StoCash.Email.Tests;

/// <summary>The integrator's callbacks, delivered the way a run delivers them.</summary>
internal sealed partial class IngestionPipelineFixture
{
	internal PaymentCallbackDelivery Delivery =>
		new(
			_database.Context,
			Callbacks.Notifier,
			_timeProvider,
			NullLogger<PaymentCallbackDelivery>.Instance
		);

	/// <summary>What the worker does after a batch.</summary>
	internal Task<int> DeliverCallbacksAsync() => Delivery.DeliverPendingAsync();
}
