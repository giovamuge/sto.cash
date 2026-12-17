using System.Net;
using StoCash.Domain.Codes;

namespace StoCash.Mobile.Client.Tests;

/// <summary>Payment codes, as the phone creates and lists them.</summary>
public class PaymentCodeClientTests
{
	private const string Code = """
		{"id":"5f0c7c1e-6b1d-4f0e-9a51-1b2c3d4e5f60","code":"CORSO25","title":"Corso","amount":120,
		"currency":"EUR","payoutAccountId":null,"maxQuantity":2,"validUntil":null,"maxPayments":20,
		"issuedCount":20,"isActive":true,"availability":"SoldOut",
		"createdAt":"2026-12-01T10:00:00Z","updatedAt":"2026-12-01T10:00:00Z"}
		""";

	[Fact]
	public async Task A_code_is_created_with_its_price_and_read_back_with_its_availability()
	{
		var handler = new StubHttp(HttpStatusCode.Created, Code);

		var created = await StubHttp
			.Client(handler)
			.CreatePaymentCodeAsync(
				new SavePaymentCodeRequest("CORSO25", "Corso", 120m, "EUR", null, MaxQuantity: 2)
			);

		Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
		Assert.EndsWith("/payment-codes", handler.LastRequest.RequestUri!.AbsolutePath);
		Assert.Contains("\"amount\":120", handler.LastBody);
		Assert.Contains("\"maxQuantity\":2", handler.LastBody);
		Assert.Equal(CodeAvailability.SoldOut, created.Availability);
	}

	[Fact]
	public async Task The_list_reads_every_code()
	{
		var handler = new StubHttp(HttpStatusCode.OK, $"[{Code}]");

		var codes = await StubHttp.Client(handler).ListPaymentCodesAsync();

		Assert.Equal("CORSO25", Assert.Single(codes).Code);
	}
}
