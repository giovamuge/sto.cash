using System.Net;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// The ledger read. The status matters most: it is the domain's own
/// PaymentStatus on both sides, and the API sends it as a string — a client
/// expecting a number would deserialise every payment as Pending.
/// </summary>
public class PaymentReadTests
{
	private const string Body = """
		[
		  {
		    "id": "e97b9422-b9dd-46ef-ad3f-3275577517df",
		    "token": "PAY5V1PQVWW",
		    "amount": 42.50,
		    "currency": "EUR",
		    "expectedPayerIban": null,
		    "status": "NeedsReview",
		    "createdAt": "2026-09-01T13:23:44.318431+00:00",
		    "expiresAt": "2026-09-02T13:23:44.318431+00:00",
		    "paidAt": null,
		    "callbackUrl": null,
		    "callbackNotifiedAt": null,
		    "payoutAccountId": null,
		    "payerName": "Mario Rossi"
		  }
		]
		""";

	[Fact]
	public async Task ListPayments_ReadsTheStatusAsTheDomainEnum()
	{
		var handler = new StubHttp(HttpStatusCode.OK, Body);

		var payments = await StubHttp.Client(handler, token: "st_live").ListPaymentsAsync();

		var payment = Assert.Single(payments);
		Assert.Equal(PaymentStatus.NeedsReview, payment.Status);
		Assert.Equal(42.50m, payment.Amount);
		Assert.Equal("Mario Rossi", payment.PayerName);
	}

	[Fact]
	public async Task ListPaymentsPage_AsksByCursorAndReturnsTheNextOne()
	{
		var handler = new StubHttp(HttpStatusCode.OK, Body, ("X-Next-Cursor", "abc/+="));

		var page = await StubHttp
			.Client(handler, token: "st_live")
			.ListPaymentsPageAsync(PaymentStatus.Pending, new ListPage("c1 2", 30));

		Assert.Single(page.Items);
		Assert.Equal("abc/+=", page.Next);
		Assert.Equal(
			"/payments?limit=30&status=Pending&cursor=c1%202",
			handler.LastRequest!.RequestUri!.PathAndQuery
		);
	}

	[Fact]
	public async Task ListPaymentsPage_ThePageWithoutACursorHeaderIsTheLast()
	{
		var handler = new StubHttp(HttpStatusCode.OK, "[]");

		var page = await StubHttp
			.Client(handler, token: "st_live")
			.ListPaymentsPageAsync(null, new ListPage(null, 5));

		Assert.Null(page.Next);
		Assert.Equal("/payments?limit=5", handler.LastRequest!.RequestUri!.PathAndQuery);
	}

	[Fact]
	public async Task ListPayments_SendsTheStoredSessionAsABearerToken()
	{
		var handler = new StubHttp(HttpStatusCode.OK, "[]");

		await StubHttp.Client(handler, token: "st_live").ListPaymentsAsync();

		Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization!.Scheme);
		Assert.Equal("st_live", handler.LastRequest.Headers.Authorization.Parameter);
	}
}
