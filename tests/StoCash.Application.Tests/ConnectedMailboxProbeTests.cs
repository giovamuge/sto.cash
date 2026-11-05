namespace StoCash.Application.Tests;

/// <summary>
/// "My filter is in place": the probe that has to come back through the
/// owner's own filter, carrying the words that filter looks for.
/// </summary>
public sealed class ConnectedMailboxProbeTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeEmailSender _emailSender = new();

	private ConnectedMailboxService Service(DeploymentMode mode = DeploymentMode.Cloud) =>
		TestMailboxes.Service(_database.Context, _time, mode, _emailSender);

	[Fact]
	public async Task SendProbeAsync_MailsTheOwnersAddressWithTheMarkerAndAFreshCode()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner, "user@fastmail.com");

		var sent = await Service().SendProbeAsync(Owner, mailbox.Id);

		var probe = Assert.Single(_emailSender.SentMessages);
		Assert.Equal("user@fastmail.com", probe.To);
		Assert.Contains(FilterMarker.VerifyMarker, probe.Subject);
		Assert.StartsWith("VRFY", sent!.VerificationCode);
		Assert.Contains(sent.VerificationCode!, probe.Subject);
	}

	[Fact]
	public async Task SendProbeAsync_RegeneratesTheCodeOnEverySend()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);

		var first = (await Service().SendProbeAsync(Owner, mailbox.Id))!.VerificationCode;
		var second = (await Service().SendProbeAsync(Owner, mailbox.Id))!.VerificationCode;

		Assert.NotEqual(first, second);
		Assert.Equal(2, _emailSender.SentMessages.Count);
	}

	/// <summary>
	/// A filter that looks for "bonifico in ingresso" only forwards a probe
	/// that says it.
	/// </summary>
	[Fact]
	public async Task SendProbeAsync_CarriesTheWordsTheOwnersFilterLooksFor()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		await Service()
			.SetProbeKeywordsAsync(Owner, mailbox.Id, ["bonifico in ingresso", "accredito"]);

		await Service().SendProbeAsync(Owner, mailbox.Id);

		var probe = Assert.Single(_emailSender.SentMessages);
		Assert.Contains("bonifico in ingresso\naccredito", probe.Body);
	}

	[Fact]
	public async Task SendProbeAsync_LeavesTheMailboxRetryable_WhenSendingFails()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		_emailSender.ShouldThrow = true;

		var result = await Service().SendProbeAsync(Owner, mailbox.Id);

		Assert.NotNull(result);
		Assert.Equal(EmailConnectionState.Pending, result.State);
	}

	[Fact]
	public async Task SendProbeAsync_ForSomeoneElsesMailbox_ReturnsNull()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Guid.NewGuid());

		Assert.Null(await Service().SendProbeAsync(Owner, mailbox.Id));
		Assert.Empty(_emailSender.SentMessages);
	}

	[Fact]
	public async Task SendProbeAsync_InSelfHostedMode_SendsNothing()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);

		var result = await Service(DeploymentMode.SelfHosted).SendProbeAsync(Owner, mailbox.Id);

		Assert.Null(result!.VerificationCode);
		Assert.Empty(_emailSender.SentMessages);
	}

	[Fact]
	public async Task SetProbeKeywordsAsync_ForSomeoneElsesMailbox_ReturnsNull()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Guid.NewGuid());

		Assert.Null(await Service().SetProbeKeywordsAsync(Owner, mailbox.Id, ["accredito"]));
	}

	public void Dispose() => _database.Dispose();
}
