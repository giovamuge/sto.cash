using System.Net;
using StoCash.Domain.Schedules;

namespace StoCash.Mobile.Client.Tests;

/// <summary>The redesigned API, as the phone reads and writes it.</summary>
public class ClientContractTests
{
	[Fact]
	public async Task A_refusal_carries_the_APIs_own_reason()
	{
		var handler = new StubHttp(
			HttpStatusCode.BadRequest,
			"""{"title":"Bad Request","status":400,"detail":"Amount must be positive.","code":"invalid_request"}"""
		);

		var failure = await Assert.ThrowsAsync<ApiException>(() =>
			StubHttp.Client(handler).CreatePaymentAsync(new CreatePaymentRequest(1m, "EUR"))
		);

		Assert.Equal("invalid_request", failure.Code);
		Assert.Equal("Amount must be positive.", failure.Detail);
	}

	/// <summary>
	/// The phone asks for Google's consent page and the return that hands the
	/// outcome back to the app; it never sends a password.
	/// </summary>
	[Fact]
	public async Task Connecting_gmail_asks_for_the_consent_page_and_the_apps_return()
	{
		var handler = new StubHttp(
			HttpStatusCode.OK,
			"""{"url":"https://accounts.google.com/o/oauth2/v2/auth?x=1"}"""
		);

		var start = await StubHttp
			.Client(handler)
			.AuthorizeGmailAsync(new GmailAuthorizeRequest("/mailboxes/app", "a@gmail.com"));

		Assert.StartsWith("https://accounts.google.com/", start.Url);
		Assert.Contains("\"returnUrl\":\"/mailboxes/app\"", handler.LastBody);
		Assert.DoesNotContain("password", handler.LastBody, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public async Task A_refusal_without_a_JSON_body_is_no_reason_not_a_crash()
	{
		var handler = new StubHttp(HttpStatusCode.BadGateway, "<html>proxy</html>");

		var failure = await Assert.ThrowsAsync<ApiException>(() =>
			StubHttp.Client(handler).ListSchedulesAsync()
		);

		Assert.Null(failure.Code);
	}

	[Fact]
	public async Task A_request_is_sent_with_its_due_date_and_reminders()
	{
		var handler = new StubHttp(HttpStatusCode.Created, PaymentJson);

		var payment = await StubHttp
			.Client(handler)
			.CreatePaymentAsync(
				new CreatePaymentRequest(
					24.5m,
					"EUR",
					Description: "Cena",
					DueDate: new DateOnly(2026, 10, 1),
					PayerEmail: "l@x.it"
				)
			);

		Assert.Contains("\"dueDate\":\"2026-10-01\"", handler.LastBody);
		Assert.Contains("\"reminders\":true", handler.LastBody);
		Assert.Equal("Cena", payment.Description);
		Assert.Equal(new DateOnly(2026, 10, 1), payment.DueDate);
	}

	[Fact]
	public async Task Schedules_travel_with_their_frequency_as_a_string()
	{
		var handler = new StubHttp(
			HttpStatusCode.Created,
			"""
			{"id":"852c19a2-bc7a-4f8e-8363-b26313e32799","amount":450,"currency":"EUR","description":"Affitto",
			 "payerName":null,"payerEmail":null,"payoutAccountId":null,"frequency":"Monthly","interval":1,
			 "firstDueDate":"2026-10-01","occurrences":null,"generatedCount":1,"nextDueDate":"2026-11-01",
			 "status":"Active","createdAt":"2026-09-29T00:00:00+00:00"}
			"""
		);

		var schedule = await StubHttp
			.Client(handler)
			.CreateScheduleAsync(
				new CreateScheduleRequest(450m, "EUR", Frequency.Monthly, new DateOnly(2026, 10, 1))
			);

		Assert.Contains("\"frequency\":\"Monthly\"", handler.LastBody);
		Assert.Equal(new DateOnly(2026, 11, 1), schedule.NextDueDate);
		Assert.Equal(ScheduleStatus.Active, schedule.Status);
	}

	[Fact]
	public async Task A_missing_profile_is_null_not_an_error()
	{
		var profile = await StubHttp
			.Client(new StubHttp(HttpStatusCode.NotFound))
			.GetProfileAsync();

		Assert.Null(profile);
	}

	[Fact]
	public async Task The_probe_goes_to_the_mailbox()
	{
		var id = Guid.NewGuid();
		var handler = new StubHttp(
			HttpStatusCode.OK,
			$$"""
			{"id":"{{id}}","address":"a@gmail.com","provider":"Gmail","method":"Forwarding",
			 "ingestAddress":"x@in.sto.cash","state":"Pending","forwardingConfirmationCode":null,
			 "forwardingConfirmationUrl":null,"forwardingBlocked":false,"probeKeywords":["bonifico in ingresso"],
			 "createdAt":"2026-09-29T00:00:00+00:00","verifiedAt":null}
			"""
		);

		var mailbox = await StubHttp.Client(handler).SendMailboxProbeAsync(id);

		Assert.EndsWith(
			$"/connected-mailboxes/{id}/send-probe",
			handler.LastRequest!.RequestUri!.AbsolutePath
		);
		Assert.Equal(["bonifico in ingresso"], mailbox.ProbeKeywords);
	}

	[Fact]
	public async Task Detection_is_turned_on_on_the_account()
	{
		var id = Guid.NewGuid();
		var source = Guid.NewGuid();
		var handler = new StubHttp(
			HttpStatusCode.OK,
			$$"""
			{"id":"{{id}}","displayName":"Fineco","iban":null,"holderName":null,"bic":null,
			 "payPalHandle":"x","satispayHandle":null,"revolutHandle":null,"isDefault":true,
			 "supportsSepaQr":false,"notificationSourceId":"{{source}}","createdAt":"2026-09-29T00:00:00+00:00"}
			"""
		);

		var account = await StubHttp
			.Client(handler)
			.EnableDetectionAsync(
				id,
				new EnableDetectionRequest(Guid.NewGuid(), "FinecoBank", "@finecobank.com")
			);

		Assert.Equal(HttpMethod.Put, handler.LastRequest!.Method);
		Assert.EndsWith(
			$"/payout-accounts/{id}/detection",
			handler.LastRequest.RequestUri!.AbsolutePath
		);
		Assert.Contains("\"senderPattern\":\"@finecobank.com\"", handler.LastBody);
		Assert.Equal(source, account.NotificationSourceId);
	}

	private const string PaymentJson = """
		{"id":"e97b9422-b9dd-46ef-ad3f-3275577517df","token":"PAY5V1PQVWW","amount":24.50,"currency":"EUR",
		 "expectedPayerIban":null,"status":"Pending","createdAt":"2026-09-01T13:23:44+00:00",
		 "expiresAt":"2026-10-31T13:23:44+00:00","paidAt":null,"callbackUrl":null,"callbackNotifiedAt":null,
		 "payoutAccountId":null,"payerName":null,"description":"Cena","dueDate":"2026-10-01",
		 "payerEmail":"l@x.it","remindersEnabled":true,"scheduleId":null}
		""";
}
