using System.Globalization;
using System.Text.Json;
using StoCash.Application.Banking;

namespace StoCash.Banking.EnableBanking;

/// <summary>
/// One Enable Banking transaction to a <see cref="BankCredit"/>, or nothing.
/// Ported from fine's <c>BookedTransaction::parse</c>, narrowed to what
/// StoCash keeps: booked incoming credits only. A debit, a pending entry, or
/// one whose amount or date cannot be read is dropped here, before anything
/// is stored or reconciled. Fields of an unexpected shape are ignored rather
/// than failing the transaction; text fields are capped, since the payer
/// wrote them.
/// </summary>
internal static class CreditReader
{
	private const int MaxText = 500;

	public static BankCredit? Read(JsonElement transaction)
	{
		if (transaction.ValueKind != JsonValueKind.Object)
		{
			return null;
		}

		if (Text(transaction, "status") is { } status && status != "BOOK")
		{
			return null;
		}

		if (
			!transaction.TryGetProperty("transaction_amount", out var money)
			|| money.ValueKind != JsonValueKind.Object
			|| Text(money, "amount") is not { } raw
			|| !decimal.TryParse(
				raw,
				NumberStyles.Number,
				CultureInfo.InvariantCulture,
				out var amount
			)
		)
		{
			return null;
		}

		var credit = Text(transaction, "credit_debit_indicator") switch
		{
			"CRDT" => true,
			"DBIT" => false,
			_ => amount > 0,
		};
		if (!credit || amount == 0)
		{
			return null;
		}

		var date =
			Date(transaction, "booking_date")
			?? Date(transaction, "value_date")
			?? Date(transaction, "transaction_date");
		if (date is null)
		{
			return null;
		}

		return new BankCredit(
			date.Value,
			Math.Abs(amount),
			Text(money, "currency")?.ToUpperInvariant() ?? "EUR",
			Nested(transaction, "debtor", "name"),
			Nested(transaction, "debtor_account", "iban")?.Replace(" ", "").ToUpperInvariant(),
			Remittance(transaction),
			Text(transaction, "entry_reference")
		);
	}

	private static string? Text(JsonElement element, string name)
	{
		if (
			!element.TryGetProperty(name, out var value)
			|| value.ValueKind != JsonValueKind.String
			|| value.GetString() is not { } text
			|| string.IsNullOrWhiteSpace(text)
		)
		{
			return null;
		}

		text = text.Trim();
		return text.Length > MaxText ? text[..MaxText] : text;
	}

	private static string? Nested(JsonElement element, string parent, string name) =>
		element.TryGetProperty(parent, out var child) && child.ValueKind == JsonValueKind.Object
			? Text(child, name)
			: null;

	private static DateOnly? Date(JsonElement element, string name) =>
		Text(element, name) is { Length: >= 10 } text
		&& DateOnly.TryParseExact(
			text[..10],
			"yyyy-MM-dd",
			CultureInfo.InvariantCulture,
			DateTimeStyles.None,
			out var date
		)
			? date
			: null;

	/// <summary>The remittance lines joined: where the causale, and so the token, lives.</summary>
	private static string? Remittance(JsonElement element)
	{
		if (
			!element.TryGetProperty("remittance_information", out var lines)
			|| lines.ValueKind != JsonValueKind.Array
		)
		{
			return null;
		}

		var joined = string.Join(
			' ',
			lines
				.EnumerateArray()
				.Where(line => line.ValueKind == JsonValueKind.String)
				.Select(line => line.GetString()!.Trim())
				.Where(line => line.Length > 0)
		);
		if (joined.Length == 0)
		{
			return null;
		}

		return joined.Length > MaxText ? joined[..MaxText] : joined;
	}
}
