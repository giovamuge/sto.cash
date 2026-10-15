using System.Text;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// Connecting Gmail with the owner's consent: no password, a read-only grant
/// held sealed, attached to the account that asked, and revocable.
/// </summary>
public sealed class GmailConnectionServiceTests : IAsyncLifetime
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeGmailAuthorization _google = new();
	private SqliteAuthTestDatabase _auth = null!;

	public async Task InitializeAsync() => _auth = await SqliteAuthTestDatabase.CreateAsync();

	public async Task DisposeAsync()
	{
		await _auth.DisposeAsync();
		_database.Dispose();
	}

	private GmailConnectionService Service() =>
		new(
			_database.Context,
			TestMailboxes.Service(_database.Context, _time),
			new OAuthAuthorizationStateStore(_auth.Connections),
			_google,
			SecretProtectorTests.Configured(),
			_time,
			Options.Create(new OAuthOptions { RedirectBaseUrl = "https://sto.cash" })
		);

	private async Task<string> StartAsync(string? returnUrl = "/banks")
	{
		var url = await Service().StartAsync(Owner, returnUrl, "anna@gmail.com");
		Assert.NotNull(url);
		return _google.LastState!;
	}

	[Fact]
	public async Task Consenting_connects_the_owners_mailbox_and_keeps_the_grant_sealed()
	{
		var state = await StartAsync();

		var outcome = await Service().CompleteAsync("code", state);

		Assert.Equal(GmailConnectStatus.Connected, outcome.Status);
		Assert.Equal("/banks", outcome.ReturnUrl);

		var mailbox = Assert.Single(_database.Context.ConnectedMailboxes);
		Assert.Equal(Owner, mailbox.OwnerUserId);
		Assert.Equal("anna@gmail.com", mailbox.Address);
		Assert.Equal(MailboxMethod.Direct, mailbox.Method);
		Assert.Equal(EmailConnectionState.Connected, mailbox.State);

		var credential = Assert.Single(_database.Context.MailboxCredentials);
		Assert.DoesNotContain(
			"refresh-token",
			Encoding.UTF8.GetString(credential.ProtectedRefreshToken)
		);
		Assert.Equal(_time.GetUtcNow().ToUnixTimeMilliseconds(), credential.WatchFrom);
		Assert.Equal("anna@gmail.com", _google.LastLoginHint);
	}

	/// <summary>
	/// Google lets the owner untick the Gmail box and still completes the
	/// exchange. A token that cannot read mail is handed back, not kept.
	/// </summary>
	[Fact]
	public async Task Unticking_gmail_access_stores_nothing_and_hands_the_token_back()
	{
		_google.Grant = new GmailGrant("anna@gmail.com", "refresh-token-2", false);
		var state = await StartAsync();

		var outcome = await Service().CompleteAsync("code", state);

		Assert.Equal(GmailConnectStatus.ScopeNotGranted, outcome.Status);
		Assert.Empty(_database.Context.MailboxCredentials);
		Assert.Equal(["refresh-token-2"], _google.Revoked);
	}

	[Fact]
	public async Task A_callback_cannot_be_replayed()
	{
		var state = await StartAsync();
		await Service().CompleteAsync("code", state);

		var replay = await Service().CompleteAsync("code", state);

		Assert.Equal(GmailConnectStatus.InvalidState, replay.Status);
	}

	/// <summary>A sign-in's state names nobody's mailbox, so it cannot attach a grant.</summary>
	[Fact]
	public async Task A_sign_in_state_cannot_complete_a_mailbox_grant()
	{
		var signIn = OAuthAuthorizationState.Issue(
			AuthProvider.Google,
			null,
			_time.GetUtcNow(),
			TimeSpan.FromMinutes(10)
		);
		await new OAuthAuthorizationStateStore(_auth.Connections).AddAsync(signIn.State);

		var outcome = await Service().CompleteAsync("code", signIn.StateToken);

		Assert.Equal(GmailConnectStatus.InvalidState, outcome.Status);
		Assert.Empty(_database.Context.ConnectedMailboxes);
	}

	[Fact]
	public async Task Disconnecting_revokes_at_google_and_deletes_the_grant()
	{
		await Service().CompleteAsync("code", await StartAsync());
		var mailbox = Assert.Single(_database.Context.ConnectedMailboxes);

		Assert.True(await Service().DisconnectAsync(Owner, mailbox.Id));

		Assert.Empty(_database.Context.MailboxCredentials);
		Assert.Equal(["refresh-token-1"], _google.Revoked);
		Assert.Equal(MailboxMethod.Forwarding, mailbox.Method);
		Assert.Equal(EmailConnectionState.Disconnected, mailbox.State);
	}

	[Fact]
	public async Task Without_a_google_client_the_option_is_not_offered()
	{
		_google.IsConfigured = false;

		Assert.Null(await Service().StartAsync(Owner, null, null));
	}

	[Fact]
	public async Task An_absolute_return_url_is_dropped_rather_than_followed()
	{
		var state = await StartAsync("https://evil.example/");

		var outcome = await Service().CompleteAsync("code", state);

		Assert.Null(outcome.ReturnUrl);
	}
}
