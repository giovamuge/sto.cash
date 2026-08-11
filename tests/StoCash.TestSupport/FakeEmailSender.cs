namespace StoCash.TestSupport;

public sealed class FakeEmailSender : IEmailSender
{
	public List<OutgoingEmailMessage> SentMessages { get; } = [];
	public bool ShouldThrow { get; set; }

	public Task SendAsync(
		OutgoingEmailMessage message,
		CancellationToken cancellationToken = default
	)
	{
		if (ShouldThrow)
		{
			throw new InvalidOperationException("Simulated email delivery failure.");
		}

		SentMessages.Add(message);
		return Task.CompletedTask;
	}
}
