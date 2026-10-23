namespace StoCash.Api.Tests;

/// <summary>
/// The response contracts are the API's published shape: a field silently
/// dropped from a mapping is invisible to the domain tests and to the host
/// smoke tests, which only assert status codes. These pin the mappings.
/// </summary>
public class ContractMappingTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public void PaymentResponse_CarriesEveryPersistedField()
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			42.50m,
			"eur",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromHours(24),
			"IT60 X054 2811 1010 0000 0123 456"
		);

		var response = PaymentResponse.FromDomain(payment);

		Assert.Equal(payment.Id, response.Id);
		Assert.Equal("PAYX7K29Q4M", response.Token);
		Assert.Equal(42.50m, response.Amount);
		Assert.Equal("EUR", response.Currency);
		Assert.Equal("IT60X0542811101000000123456", response.ExpectedPayerIban);
		Assert.Equal(PaymentStatus.Pending, response.Status);
		Assert.Equal(Now, response.CreatedAt);
		Assert.Equal(Now.AddHours(24), response.ExpiresAt);
		Assert.Null(response.PaidAt);
	}

	[Fact]
	public void PaymentResponse_ExposesPaidAt_OnceMarkedPaid()
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			10m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromHours(24)
		);
		payment.TryMarkPaid(10m, "EUR", Now.AddMinutes(5), Now.AddMinutes(5));

		var response = PaymentResponse.FromDomain(payment);

		Assert.Equal(PaymentStatus.Paid, response.Status);
		Assert.Equal(Now.AddMinutes(5), response.PaidAt);
	}

	[Fact]
	public void NotificationSourceResponse_CarriesEveryExtractionLabel()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Fineco",
			"@finecobank.com",
			FilterFormat.Gmail,
			"VRFYX7K29Q4M",
			Now,
			["bonifico"],
			amountLabel: "Importo",
			ibanLabel: "IBAN mittente",
			debtorLabel: "Ordinante"
		);

		var response = NotificationSourceResponse.FromDomain(source);

		Assert.Equal("Fineco", response.DisplayName);
		Assert.Equal("@finecobank.com", response.SenderPattern);
		Assert.Equal(["bonifico"], response.ContentKeywords);
		Assert.Equal(FilterFormat.Gmail, response.FilterFormat);
		Assert.Equal(source.ConnectedMailboxId, response.ConnectedMailboxId);
		Assert.Equal("Importo", response.AmountLabel);
		Assert.Equal("IBAN mittente", response.IbanLabel);
		Assert.Equal("Ordinante", response.DebtorLabel);
		Assert.Equal(EmailConnectionState.Pending, response.State);
		Assert.Null(response.VerifiedAt);
	}

	[Fact]
	public void NotificationSourceResponse_NeverExposesTheVerificationCode()
	{
		// The OTP is a secret shared with the mailbox, not part of the public
		// resource: only the development-only endpoint may reveal it.
		var properties = typeof(NotificationSourceResponse).GetProperties();

		Assert.DoesNotContain(properties, property => property.Name.Contains("Verification"));
	}

	[Fact]
	public void ExtractionTemplateResponse_CarriesTemplateBodyAndOwner()
	{
		var sourceId = Guid.NewGuid();
		var template = ExtractionTemplate.Create(sourceId, "Bonifico", "Importo: {{amount}}", Now);

		var response = ExtractionTemplateResponse.FromDomain(template);

		Assert.Equal(template.Id, response.Id);
		Assert.Equal(sourceId, response.NotificationSourceId);
		Assert.Equal("Bonifico", response.Name);
		Assert.Equal("Importo: {{amount}}", response.BodyText);
		Assert.Equal(Now, response.CreatedAt);
	}

	[Fact]
	public void ReconciliationResponse_CarriesOutcomeAndPaymentId()
	{
		var paymentId = Guid.NewGuid();

		var response = ReconciliationResponse.FromResult(
			new ReconciliationResult(ReconciliationOutcome.Matched, paymentId)
		);

		Assert.Equal(ReconciliationOutcome.Matched, response.Outcome);
		Assert.Equal(paymentId, response.PaymentId);
	}
}
