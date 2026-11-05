namespace StoCash.TestSupport;

public sealed class FakeEmailSender : IEmailSender
{
	public List<OutgoingEmailMessage> SentMessages { get; } = [];
	public bool ShouldThrow { get; set; }

	/// <summary>The run is stopped (cancelled) when it tries to send more than this many.</summary>
	public int? CancelAfter { get; set; }

	public Task SendAsync(
		OutgoingEmailMessage message,
		CancellationToken cancellationToken = default
	)
	{
		if (ShouldThrow)
		{
			throw new InvalidOperationException("Simulated email delivery failure.");
		}

		if (CancelAfter is { } allowed && SentMessages.Count >= allowed)
		{
			throw new OperationCanceledException("Simulated stop of the run.");
		}

		SentMessages.Add(message);
		return Task.CompletedTask;
	}
}
