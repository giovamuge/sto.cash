using System.Text.Json;

namespace StoCash.Banking.Tests;

/// <summary>
/// What survives the bank's ledger: booked incoming credits, reduced to the
/// signals reconciliation reads. Everything else is dropped before it is stored.
/// </summary>
public sealed class CreditReaderTests
{
	private static BankCredit? Read(string json) =>
		CreditReader.Read(JsonDocument.Parse(json).RootElement);

	[Fact]
	public void A_booked_credit_keeps_its_payer_and_reference()
	{
		var credit = Read(
			"""
			{"status":"BOOK","credit_debit_indicator":"CRDT",
			 "transaction_amount":{"amount":"42.50","currency":"eur"},
			 "booking_date":"2026-01-10","value_date":"2026-01-09",
			 "debtor":{"name":" Marco Bianchi "},"debtor_account":{"iban":"it02 l123 4512 3451 2345 6789 012"},
			 "creditor":{"name":"Anna"},
			 "remittance_information":["Cena", 7, " PAYX7K29Q4M "],
			 "entry_reference":"E-1"}
			"""
		);

		Assert.NotNull(credit);
		Assert.Equal(new DateOnly(2026, 1, 10), credit.BookingDate);
		Assert.Equal(42.50m, credit.Amount);
		Assert.Equal("EUR", credit.Currency);
		Assert.Equal("Marco Bianchi", credit.Debtor);
		Assert.Equal("IT02L1234512345123456789012", credit.DebtorIban);
		Assert.Equal("Cena PAYX7K29Q4M", credit.Reference);
		Assert.Equal("E-1", credit.TransactionId);
	}

	[Theory]
	[InlineData(
		"""{"status":"BOOK","credit_debit_indicator":"DBIT","transaction_amount":{"amount":"12.99"},"booking_date":"2026-01-10"}"""
	)]
	[InlineData(
		"""{"status":"PDNG","credit_debit_indicator":"CRDT","transaction_amount":{"amount":"5"},"booking_date":"2026-01-10"}"""
	)]
	[InlineData("""{"transaction_amount":{"amount":"-5"},"booking_date":"2026-01-10"}""")]
	[InlineData(
		"""{"credit_debit_indicator":"CRDT","transaction_amount":{"amount":"abc"},"booking_date":"2026-01-10"}"""
	)]
	[InlineData("""{"credit_debit_indicator":"CRDT","transaction_amount":{"amount":"5"}}""")]
	[InlineData(
		"""{"credit_debit_indicator":"CRDT","transaction_amount":"5","booking_date":"2026-01-10"}"""
	)]
	[InlineData("[]")]
	public void Debits_pending_and_unreadable_entries_are_dropped(string json) =>
		Assert.Null(Read(json));

	[Fact]
	public void Without_an_indicator_a_positive_amount_is_a_credit_and_the_date_falls_back()
	{
		var credit = Read(
			"""{"transaction_amount":{"amount":"5"},"value_date":"2026-01-09T10:00:00","debtor":"not an object"}"""
		);

		Assert.NotNull(credit);
		Assert.Equal(new DateOnly(2026, 1, 9), credit.BookingDate);
		Assert.Equal("EUR", credit.Currency);
		Assert.Null(credit.Debtor);
	}

	/// <summary>The payer wrote the reference: what is kept of it is bounded.</summary>
	[Fact]
	public void Payer_text_is_capped()
	{
		var long_ = new string('x', 10_000);
		var credit = Read(
			$$$"""{"credit_debit_indicator":"CRDT","transaction_amount":{"amount":"5"},"booking_date":"2026-01-10","remittance_information":["{{{long_}}}"],"debtor":{"name":"{{{long_}}}"}}"""
		);

		Assert.Equal(500, credit!.Reference!.Length);
		Assert.Equal(500, credit.Debtor!.Length);
	}
}
