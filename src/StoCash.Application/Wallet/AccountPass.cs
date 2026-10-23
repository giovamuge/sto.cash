using System.Text.Json;
using StoCash.Application.Configuration;
using StoCash.Domain.Payouts;

namespace StoCash.Application.Wallet;

/// <summary>
/// One payout account as a generic Wallet pass — a ticket that carries the
/// account's QR, not a payment card. The front names the account and how it
/// is paid; the code is the same one the phone's card shows
/// (<see cref="PayoutCode"/>); the back says what scanning it does. Labels are
/// keys, translated by Wallet from the pass's it/en strings.
/// </summary>
internal static class AccountPass
{
	internal static byte[] Json(PayoutAccount account, string code, WalletOptions options)
	{
		var bank = !string.IsNullOrWhiteSpace(account.Iban);
		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer))
		{
			json.WriteStartObject();
			json.WriteNumber("formatVersion", 1);
			json.WriteString("passTypeIdentifier", options.PassTypeIdentifier);
			json.WriteString("teamIdentifier", options.TeamIdentifier);
			json.WriteString("organizationName", options.OrganizationName);
			json.WriteString("serialNumber", account.Id.ToString("N"));
			json.WriteString("description", $"{options.OrganizationName} · {account.DisplayName}");
			json.WriteString("backgroundColor", Background(account));
			json.WriteString("foregroundColor", "rgb(255, 255, 255)");
			json.WriteString("labelColor", "rgb(236, 220, 192)");

			json.WriteStartObject("generic");
			Fields(json, "primaryFields", ("name", Kind(account), account.DisplayName));
			if (bank)
			{
				Fields(json, "secondaryFields", ("holder", "HOLDER", account.HolderName ?? ""));
				Fields(json, "auxiliaryFields", ("iban", "IBAN", Grouped(account.Iban!)));
			}
			else
			{
				Fields(json, "secondaryFields", ("link", "LINK", Display(code)));
			}
			Fields(
				json,
				"backFields",
				("how", "HOW_TO_PAY", bank ? "HOW_TO_PAY_BANK" : "HOW_TO_PAY_LINK")
			);
			json.WriteEndObject();

			json.WriteStartArray("barcodes");
			json.WriteStartObject();
			json.WriteString("format", "PKBarcodeFormatQR");
			json.WriteString("message", code);
			json.WriteString("messageEncoding", "utf-8");
			json.WriteEndObject();
			json.WriteEndArray();

			json.WriteEndObject();
		}
		return buffer.ToArray();
	}

	internal static readonly IReadOnlyDictionary<string, string> Italian = new Dictionary<
		string,
		string
	>
	{
		["KIND_BANK"] = "Conto bancario",
		["KIND_PAYPAL"] = "PayPal",
		["KIND_REVOLUT"] = "Revolut",
		["KIND_SATISPAY"] = "Satispay",
		["HOLDER"] = "Intestatario",
		["LINK"] = "Link",
		["HOW_TO_PAY"] = "Come pagare",
		["HOW_TO_PAY_BANK"] =
			"Inquadra il QR con l'app della tua banca: IBAN e intestatario si compilano da soli, inserisci l'importo.",
		["HOW_TO_PAY_LINK"] = "Inquadra il QR con la fotocamera: si apre la pagina per pagare.",
	};

	internal static readonly IReadOnlyDictionary<string, string> English = new Dictionary<
		string,
		string
	>
	{
		["KIND_BANK"] = "Bank account",
		["KIND_PAYPAL"] = "PayPal",
		["KIND_REVOLUT"] = "Revolut",
		["KIND_SATISPAY"] = "Satispay",
		["HOLDER"] = "Holder",
		["LINK"] = "Link",
		["HOW_TO_PAY"] = "How to pay",
		["HOW_TO_PAY_BANK"] =
			"Scan the code with your banking app: IBAN and holder fill in, you add the amount.",
		["HOW_TO_PAY_LINK"] = "Scan the code with the camera to open the payment page.",
	};

	private static void Fields(
		Utf8JsonWriter json,
		string name,
		params (string Key, string Label, string Value)[] fields
	)
	{
		json.WriteStartArray(name);
		foreach (var (key, label, value) in fields)
		{
			json.WriteStartObject();
			json.WriteString("key", key);
			json.WriteString("label", label);
			json.WriteString("value", value);
			json.WriteEndObject();
		}
		json.WriteEndArray();
	}

	private static string Kind(PayoutAccount account) =>
		!string.IsNullOrWhiteSpace(account.Iban) ? "KIND_BANK"
		: !string.IsNullOrWhiteSpace(account.PayPalHandle) ? "KIND_PAYPAL"
		: !string.IsNullOrWhiteSpace(account.RevolutHandle) ? "KIND_REVOLUT"
		: "KIND_SATISPAY";

	/// <summary>The same colours as the phone's cards.</summary>
	private static string Background(PayoutAccount account) =>
		Kind(account) switch
		{
			"KIND_PAYPAL" => "rgb(0, 48, 135)",
			"KIND_REVOLUT" => "rgb(25, 28, 31)",
			"KIND_SATISPAY" => "rgb(214, 46, 53)",
			_ => "rgb(43, 29, 18)",
		};

	private static string Grouped(string iban)
	{
		var compact = iban.Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant();
		return string.Join(' ', compact.Chunk(4).Select(group => new string(group)));
	}

	private static string Display(string link) =>
		link.Replace("https://www.", "", StringComparison.Ordinal)
			.Replace("https://", "", StringComparison.Ordinal);
}
