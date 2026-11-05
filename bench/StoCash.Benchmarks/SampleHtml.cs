using System.Text;

namespace StoCash.Benchmarks;

/// <summary>
/// The HTML a notification can arrive as: what a bank really sends, and what
/// somebody with the ingest address can send instead.
///
/// Both hostile shapes are the ones the linear-time pass was written for. An
/// unclosed <c>&lt;style&gt;</c> made the old invisible-element pattern rescan
/// the rest of the message from each of them, and a run of <c>&lt;</c> with no
/// <c>&gt;</c> did the same to the tag pattern.
/// </summary>
internal static class SampleHtml
{
	public const int NotificationBytes = 100_000;
	public const int HostileRepeats = 10_000;

	private const string Transaction = """
		<table role="presentation" width="100%" style="border-collapse:collapse">
		<tr><td style="padding:4px 24px">Ordinante:</td><td>Mario Rossi</td></tr>
		<tr><td style="padding:4px 24px">Importo:</td><td><b>42,50 EUR</b></td></tr>
		<tr><td style="padding:4px 24px">Data operazione:</td><td>12/03/2026</td></tr>
		<tr><td style="padding:4px 24px">Causale:</td><td>PAYX7K29Q4M</td></tr>
		<tr><td style="padding:4px 24px">Saldo disponibile:</td><td>2.480,00 EUR</td></tr>
		</table>
		""";

	private const string Hostile =
		"<html><body><p>Importo: 42,50 EUR</p><p>Causale: PAYX7K29Q4M</p>";

	/// <summary>
	/// A bank's marketing-grade notification: a head full of CSS, nested
	/// layout tables with inline styles, tracking pixels and entities, one small
	/// table that is the transaction, and legal text around it.
	/// </summary>
	public static string Notification(int approximateBytes = NotificationBytes)
	{
		var html = new StringBuilder(approximateBytes + 4_096);
		html.Append("<html><head><meta charset=\"utf-8\"><style type=\"text/css\">");
		for (var rule = 0; html.Length < approximateBytes / 6; rule++)
		{
			html.Append($".c{rule}{{font-family:Arial,sans-serif;font-size:{10 + (rule % 6)}px;");
			html.Append("color:#333333;margin:0;padding:0;border-collapse:collapse}\n");
		}

		html.Append("</style></head><body><!--[if mso]><table><tr><td><![endif]-->");
		html.Append("<p>Gentile cliente, ecco il bonifico che hai ricevuto sul tuo conto.</p>");

		for (var block = 0; html.Length < approximateBytes; block++)
		{
			if (block == 20)
			{
				html.Append(Transaction);
			}

			html.Append(
				$"""
				<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="border-collapse:collapse"><tr><td align="left" valign="top" class="c{block
					% 40}" style="padding:12px 24px;font-family:Arial,Helvetica,sans-serif;font-size:12px;line-height:18px;color:#555555"><p style="margin:0 0 8px 0"><span style="font-weight:bold">Informativa {block}</span> Ai sensi della normativa vigente la presente comunicazione &egrave; inviata al solo destinatario indicato e non sostituisce la contabile. Per ogni esigenza il servizio clienti &egrave; raggiungibile dall&#39;area riservata.&nbsp;</p><a href="https://banca.example/privacy?utm_source=email&amp;utm_campaign={block}" style="color:#0067b1;text-decoration:underline">Maggiori informazioni</a><img src="https://banca.example/t/{block}.gif" width="1" height="1" alt=""></td></tr></table>
				"""
			);
		}

		html.Append("<!--[if mso]></td></tr></table><![endif]--></body></html>");
		return html.ToString();
	}

	/// <summary>The transaction, then ten thousand <c>&lt;style&gt;</c> that never close.</summary>
	public static string UnclosedStyles(int repeats = HostileRepeats) =>
		Hostile + string.Concat(Enumerable.Repeat("<style>", repeats)) + "</body></html>";

	/// <summary>
	/// The transaction, then a hundred thousand <c>&lt;</c> to the end of the
	/// message. No closing tags after them: a single <c>&gt;</c> anywhere later
	/// would end the first tag and leave nothing to rescan.
	/// </summary>
	public static string BareAngleBrackets(int repeats = 10 * HostileRepeats) =>
		Hostile + new string('<', repeats);
}
