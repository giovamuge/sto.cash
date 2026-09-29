using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Security;

namespace StoCash.Application.Tests;

/// <summary>Connecting an inbox with an app password: tested first, stored sealed, deletable.</summary>
public class DirectMailboxServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeTester _tester = new();

	public void Dispose() => _database.Dispose();

	private DirectMailboxService Service(SecretProtector? protector = null) =>
		new(
			_database.Context,
			TestMailboxes.Service(_database.Context, _time),
			_tester,
			protector ?? SecretProtectorTests.Configured(),
			_time
		);

	[Fact]
	public async Task A_working_login_connects_and_stores_the_password_sealed()
	{
		var result = await Service().ConnectAsync(Owner, "anna@gmail.com", "abcd efgh ijkl mnop");

		Assert.Equal(DirectConnectStatus.Connected, result.Status);
		Assert.Equal(MailboxMethod.Direct, result.Mailbox!.Method);
		Assert.Equal(EmailConnectionState.Connected, result.Mailbox.State);
		Assert.Equal("imap.gmail.com", _tester.Last!.Host);
		Assert.Equal("abcdefghijklmnop", _tester.Last.Password);

		var credential = Assert.Single(_database.Context.MailboxCredentials);
		Assert.DoesNotContain("abcd", Encoding.UTF8.GetString(credential.ProtectedPassword));
	}

	[Fact]
	public async Task A_refused_login_stores_nothing()
	{
		_tester.Result = MailboxTestResult.AuthenticationFailed;

		var result = await Service().ConnectAsync(Owner, "anna@gmail.com", "wrong");

		Assert.Equal(DirectConnectStatus.AuthenticationFailed, result.Status);
		Assert.Empty(_database.Context.MailboxCredentials);
		Assert.Empty(_database.Context.ConnectedMailboxes);
	}

	[Fact]
	public async Task An_unknown_provider_asks_for_the_host_instead_of_guessing()
	{
		var result = await Service().ConnectAsync(Owner, "anna@example.org", "secret");

		Assert.Equal(DirectConnectStatus.HostRequired, result.Status);
		Assert.Null(_tester.Last);
	}

	[Fact]
	public async Task Without_an_encryption_key_the_feature_is_off()
	{
		var result = await Service(new SecretProtector(Options.Create(new SecurityOptions())))
			.ConnectAsync(Owner, "anna@gmail.com", "secret");

		Assert.Equal(DirectConnectStatus.NotConfigured, result.Status);
	}

	[Fact]
	public async Task Disconnecting_deletes_the_credential()
	{
		var service = Service();
		var connected = await service.ConnectAsync(Owner, "anna@gmail.com", "secret");

		Assert.True(await service.DisconnectAsync(Owner, connected.Mailbox!.Id));

		Assert.Empty(_database.Context.MailboxCredentials);
		Assert.Equal(MailboxMethod.Forwarding, connected.Mailbox.Method);
		Assert.False(await service.DisconnectAsync(Guid.NewGuid(), connected.Mailbox.Id));
	}

	[Fact]
	public async Task A_bank_added_to_a_direct_inbox_is_connected_at_once()
	{
		var connected = await Service().ConnectAsync(Owner, "anna@gmail.com", "secret");
		var sources = new NotificationSourceService(
			_database.Context,
			_time,
			new VerificationProbeSender(
				new FakeEmailSender(),
				NullLogger<VerificationProbeSender>.Instance
			),
			TestMailboxes.Service(_database.Context, _time),
			Options.Create(new DeploymentOptions { Mode = DeploymentMode.Cloud })
		);

		var source = await sources.CreateAsync(
			Owner,
			connected.Mailbox!.Id,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual
		);

		Assert.Equal(EmailConnectionState.Connected, source.State);
	}

	private sealed class FakeTester : IMailboxConnectionTester
	{
		public MailboxTestResult Result { get; set; } = MailboxTestResult.Connected;
		public DirectMailboxSettings? Last { get; private set; }

		public Task<MailboxTestResult> TestAsync(
			DirectMailboxSettings settings,
			CancellationToken cancellationToken = default
		)
		{
			Last = settings;
			return Task.FromResult(Result);
		}
	}
}
