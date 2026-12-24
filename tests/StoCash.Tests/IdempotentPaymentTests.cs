using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// POST /payments with an Idempotency-Key, through the real host: a retry gets
/// the first payment back, a reused key with another body is refused, and the
/// integrator's reference and metadata come back as sent.
/// </summary>
public sealed class IdempotentPaymentTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private static async Task<HttpResponseMessage> CreateAsync(
		HttpClient client,
		string session,
		string? key,
		object body
	)
	{
		using var request = new HttpRequestMessage(HttpMethod.Post, "/payments");
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session);
		if (key is not null)
		{
			request.Headers.Add("Idempotency-Key", key);
		}
		request.Content = JsonContent.Create(body);
		return await client.SendAsync(request);
	}

	[Fact]
	public async Task A_retry_with_the_same_key_returns_the_first_payment()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var body = new
		{
			amount = 42.5m,
			currency = "EUR",
			reference = "ORD-1001",
			metadata = new Dictionary<string, string> { ["orderId"] = "1001", ["shop"] = "woo" },
		};

		var first = await CreateAsync(client, session, "order-1001", body);
		var retry = await CreateAsync(client, session, "order-1001", body);

		Assert.Equal(HttpStatusCode.Created, first.StatusCode);
		Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
		Assert.Equal("true", retry.Headers.GetValues("Idempotent-Replayed").Single());
		var created = (await first.Content.ReadFromJsonAsync<PaymentPayload>())!;
		var replayed = (await retry.Content.ReadFromJsonAsync<PaymentPayload>())!;
		Assert.Equal(created.Id, replayed.Id);
		Assert.Equal("ORD-1001", replayed.Reference);
		Assert.Equal("woo", replayed.Metadata!["shop"]);
	}

	[Fact]
	public async Task The_same_key_with_another_request_is_refused()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		await CreateAsync(client, session, "k1", new { amount = 10m, currency = "EUR" });
		var reused = await CreateAsync(
			client,
			session,
			"k1",
			new { amount = 11m, currency = "EUR" }
		);

		Assert.Equal(HttpStatusCode.Conflict, reused.StatusCode);
	}

	[Fact]
	public async Task Without_a_key_every_request_is_a_new_payment()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var body = new { amount = 10m, currency = "EUR" };

		var first = await CreateAsync(client, session, null, body);
		var second = await CreateAsync(client, session, null, body);

		Assert.NotEqual(
			(await first.Content.ReadFromJsonAsync<PaymentPayload>())!.Id,
			(await second.Content.ReadFromJsonAsync<PaymentPayload>())!.Id
		);
	}

	[Fact]
	public async Task Metadata_beyond_its_bounds_is_refused()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var refused = await CreateAsync(
			client,
			session,
			null,
			new
			{
				amount = 10m,
				currency = "EUR",
				metadata = new Dictionary<string, string> { ["not a key"] = "x" },
			}
		);

		Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
	}

	private sealed record PaymentPayload(
		Guid Id,
		string? Reference,
		Dictionary<string, string>? Metadata
	);
}
