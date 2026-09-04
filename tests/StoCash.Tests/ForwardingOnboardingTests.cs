using System.Net.Http.Json;
using StoCash.Application.Messaging;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The onboarding sequence Google imposes, end to end.
///
/// The old order could not succeed: creating a source sent the probe
/// immediately, before the user had been shown the filter, so it was never
/// forwarded and the source stayed Pending for ever. And Gmail refuses to
/// forward to an address at all until the code it mails there is pasted back
/// into its settings — a code that was unattributable while every customer
/// forwarded to the same destination.
/// </summary>
public sealed class ForwardingOnboardingTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private const string Google = "forwarding-noreply@google.com";

	private static async Task<MailboxPayload> ConnectAsync(HttpClient client, string session)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address = $"anna-{Guid.NewGuid():N}@gmail.com", provider = "Gmail" }
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<MailboxPayload>())!;
	}

	private static async Task<MailboxPayload> ReadAsync(HttpClient client, string session, Guid id)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/connected-mailboxes/{id}",
			session
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<MailboxPayload>())!;
	}

	private static async Task<SourcePayload> AddSourceAsync(
		HttpClient client,
		string session,
		Guid mailboxId
	)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/notification-sources",
			session,
			new
			{
				connectedMailboxId = mailboxId,
				displayName = "Intesa Sanpaolo",
				senderPattern = "@intesasanpaolo.com",
				filterFormat = "Gmail",
			}
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<SourcePayload>())!;
	}

	private int ProbeCount() =>
		factory.Emails.SentMessages.Count(message =>
			message.Subject.Contains(FilterMarker.VerifyMarker, StringComparison.Ordinal)
		);

	[Fact]
	public async Task Googles_confirmation_code_reaches_the_mailbox_that_received_it()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client);
		var mailbox = await ConnectAsync(client, session);

		Assert.Null(mailbox.ForwardingConfirmationCode);

		var simulated = await client.PostAsJsonAsync(
			"/dev/email/simulate",
			new
			{
				from = Google,
				subject = "(#123456789) Gmail Forwarding Confirmation",
				body = "https://mail-settings.google.com/mail/vf-ANGjdJ8-abc\n"
					+ "Confirmation code: 123456789",
				deliveredTo = mailbox.IngestAddress,
			}
		);
		simulated.EnsureSuccessStatusCode();

		var confirmed = await ReadAsync(client, session, mailbox.Id);

		Assert.Equal("123456789", confirmed.ForwardingConfirmationCode);
		Assert.Equal(
			"https://mail-settings.google.com/mail/vf-ANGjdJ8-abc",
			confirmed.ForwardingConfirmationUrl
		);
	}

	/// <summary>
	/// Creating a source sends nothing. The probe goes out only when the user
	/// says the filter is installed, which is the only moment it can come back.
	/// </summary>
	[Fact]
	public async Task The_probe_is_sent_when_the_filter_is_installed_and_not_before()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client);
		var mailbox = await ConnectAsync(client, session);

		var before = ProbeCount();
		var source = await AddSourceAsync(client, session, mailbox.Id);
		Assert.Equal(before, ProbeCount());

		var sent = await SendAsync(
			client,
			HttpMethod.Post,
			$"/notification-sources/{source.Id}/send-probe",
			session
		);
		sent.EnsureSuccessStatusCode();

		Assert.Equal(before + 1, ProbeCount());
	}

	private sealed record MailboxPayload(
		Guid Id,
		string IngestAddress,
		string State,
		string? ForwardingConfirmationCode,
		string? ForwardingConfirmationUrl,
		bool ForwardingBlocked
	);

	private sealed record SourcePayload(Guid Id);
}
