using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Sends the one-time probe that proves a customer's forwarding filter really
/// reaches StoCash's ingestion mailbox.
///
/// Delivery is best-effort by design: the mailbox's new code is already persisted
/// by the time this runs, and an SMTP failure (e.g. not configured yet) must
/// not turn a successful create/resend into a 500 — the caller can always
/// send it again.
/// </summary>
public sealed class VerificationProbeSender(
	IEmailSender emailSender,
	ILogger<VerificationProbeSender> logger
)
{
	public async Task SendAsync(
		string mailboxAddress,
		string code,
		IReadOnlyList<string> keywords,
		CancellationToken cancellationToken = default
	)
	{
		var message = new OutgoingEmailMessage(
			mailboxAddress,
			BuildSubject(code),
			BuildBody(code, keywords)
		);

		try
		{
			await emailSender.SendAsync(message, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(
				ex,
				"Failed to send verification probe to {Recipient}",
				mailboxAddress
			);
		}
	}

	private static string BuildSubject(string code) =>
		$"{FilterMarker.VerifyMarker} Codice di verifica: {code}";

	/// <summary>
	/// The words the owner declared go first, one per line, so a filter that
	/// looks for "bonifico in ingresso" finds it whichever part of the message
	/// it searches. They come from the owner's own settings and are capped by
	/// ConnectedMailbox.SetProbeKeywords; the text around them is fixed.
	/// </summary>
	private static string BuildBody(string code, IReadOnlyList<string> keywords)
	{
		var declared = keywords.Count == 0 ? string.Empty : string.Join('\n', keywords) + "\n\n";

		return $"""
			{declared}Questo messaggio verifica che il filtro di inoltro sia configurato correttamente.

			Non è necessario fare nulla: se il filtro funziona, questo messaggio verrà
			inoltrato automaticamente a sto.cash e la connessione risulterà verificata.

			Codice: {code}
			""";
	}
}
