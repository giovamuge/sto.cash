using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using StoCash.Api.Endpoints;
using StoCash.Email.Inbound;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The relay route end to end, through the real host: a signed message for a
/// customer's ingest address settles that customer's payment, and the same
/// bytes without the relay's signature are refused before anything reads them.
/// </summary>
public sealed class InboundRelayTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task ASignedMessage_SettlesThePaymentOfTheAccountItWasAddressedTo()
	{
		var (client, session, ingest, payment) = await ArrangeAsync();

		var response = await client.SendAsync(Relay(Message(payment.Token), ingest));

		Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
		Assert.Equal("Paid", (await StatusAsync(client, session, payment.Id)));
	}

	[Fact]
	public async Task TheSameMessageWithoutTheRelaysSignature_IsRefused()
	{
		var (client, session, ingest, payment) = await ArrangeAsync();

		var request = Relay(Message(payment.Token), ingest, secret: "not-the-relay");
		var response = await client.SendAsync(request);

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		Assert.Equal("Pending", (await StatusAsync(client, session, payment.Id)));
	}

	/// <summary>
	/// Checked from the headers alone, before a byte of the body is read: a
	/// replayed or unsigned request cannot make the API buffer anything.
	/// </summary>
	[Fact]
	public async Task A_stale_or_unsigned_request_is_refused_from_its_headers()
	{
		var (client, session, ingest, payment) = await ArrangeAsync();

		var stale = Relay(Message(payment.Token), ingest);
		stale.Headers.Remove(InboundEmailEndpoints.TimestampHeader);
		stale.Headers.Add(
			InboundEmailEndpoints.TimestampHeader,
			DateTimeOffset
				.UtcNow.AddHours(-1)
				.ToUnixTimeSeconds()
				.ToString(CultureInfo.InvariantCulture)
		);
		var unsigned = Relay(Message(payment.Token), ingest);
		unsigned.Headers.Remove(InboundEmailEndpoints.SignatureHeader);

		Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(stale)).StatusCode);
		Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(unsigned)).StatusCode);
		Assert.Equal("Pending", (await StatusAsync(client, session, payment.Id)));
	}

	private async Task<(HttpClient, string, string, PaymentPayload)> ArrangeAsync()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var mailbox = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address = "anna@gmail.com", provider = "Gmail" }
		);
		var ingest = (await mailbox.Content.ReadFromJsonAsync<MailboxPayload>())!.IngestAddress;

		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 7.25m, currency = "EUR" }
		);

		return (
			client,
			session,
			ingest,
			(await created.Content.ReadFromJsonAsync<PaymentPayload>())!
		);
	}

	private static byte[] Message(string token) =>
		Encoding.UTF8.GetBytes(
			"From: notifications@testbank.example\r\n"
				+ "Subject: Payment received\r\n"
				+ "Content-Type: text/plain\r\n\r\n"
				+ $"Amount: 7.25 EUR\r\nToken: {token}\r\n"
		);

	/// <summary>Signs exactly as deploy/cloudflare/email-worker.js does.</summary>
	internal static HttpRequestMessage Relay(
		byte[] raw,
		string recipient,
		string secret = StoCashHostFactory.RelaySecret
	)
	{
		var timestamp = DateTimeOffset
			.UtcNow.ToUnixTimeSeconds()
			.ToString(CultureInfo.InvariantCulture);
		var digest = RelaySignature.BodyDigest(SHA256.HashData(raw));

		var request = new HttpRequestMessage(HttpMethod.Post, "/inbound/email")
		{
			Content = new ByteArrayContent(raw),
		};
		request.Headers.Add(InboundEmailEndpoints.RecipientHeader, recipient);
		request.Headers.Add(InboundEmailEndpoints.TimestampHeader, timestamp);
		request.Headers.Add(
			InboundEmailEndpoints.SignatureHeader,
			RelaySignature.Sign(secret, timestamp, recipient, digest)
		);
		return request;
	}

	private static async Task<string> StatusAsync(HttpClient client, string session, Guid id)
	{
		var fetched = await SendAsync(client, HttpMethod.Get, $"/payments/{id}", session);
		return (await fetched.Content.ReadFromJsonAsync<PaymentPayload>())!.Status;
	}

	private sealed record PaymentPayload(Guid Id, string Token, string Status);

	private sealed record MailboxPayload(string IngestAddress);
}
