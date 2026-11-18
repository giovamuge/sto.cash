using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Email.DependencyInjection;
using StoCash.Email.Receiving;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Development:ProbeLoopback — onboarding without the inbound tunnel. The
/// probe reaches the mailbox's ingest address through the real pipeline, as
/// the owner's filter would forward it; every other message still leaves
/// through the configured service.
/// </summary>
public sealed class ProbeLoopbackTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Sending_the_probe_connects_the_mailbox_without_any_inbound_mail()
	{
		using var host = WithLoopback();
		var client = host.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var address = $"anna-{Guid.NewGuid():N}@gmail.com";

		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address = address.ToUpperInvariant(), provider = "Gmail" }
		);
		created.EnsureSuccessStatusCode();
		var mailbox = (await created.Content.ReadFromJsonAsync<MailboxPayload>())!;

		var sent = await SendAsync(
			client,
			HttpMethod.Post,
			$"/connected-mailboxes/{mailbox.Id}/send-probe",
			session
		);
		sent.EnsureSuccessStatusCode();

		var read = await SendAsync(
			client,
			HttpMethod.Get,
			$"/connected-mailboxes/{mailbox.Id}",
			session
		);
		Assert.Equal("Connected", (await read.Content.ReadFromJsonAsync<MailboxPayload>())!.State);
		Assert.DoesNotContain(
			factory.Emails.SentMessages,
			message =>
				message.Subject.Contains(FilterMarker.VerifyMarker, StringComparison.Ordinal)
				&& string.Equals(message.To, address, StringComparison.OrdinalIgnoreCase)
		);
	}

	[Fact]
	public async Task Other_mail_goes_out_through_the_configured_service()
	{
		using var host = WithLoopback();
		using var scope = host.Services.CreateScope();
		var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

		await sender.SendAsync(
			new OutgoingEmailMessage("someone@example.com", "Conferma il tuo indirizzo", "link")
		);

		Assert.IsType<ProbeLoopbackEmailSender>(sender);
		Assert.Contains(
			factory.Emails.SentMessages,
			message => message.To == "someone@example.com"
		);
	}

	/// <summary>
	/// The fixture swaps every sender for its fake; this puts the loopback back
	/// in front of it, the fake standing in for the configured service.
	/// </summary>
	private WebApplicationFactory<Program> WithLoopback() =>
		factory.WithWebHostBuilder(builder =>
			builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<IEmailSender>();
				services.AddKeyedSingleton<IEmailSender>(
					EmailServiceCollectionExtensions.DeliveryKey,
					factory.Emails
				);
				services.AddScoped<IEmailSender, ProbeLoopbackEmailSender>();
			})
		);

	private sealed record MailboxPayload(Guid Id, string State);
}
