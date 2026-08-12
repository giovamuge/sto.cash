using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Sends the one-time probe that proves a customer's forwarding filter really
/// reaches StoCash's ingestion mailbox.
///
/// Delivery is best-effort by design: the source record is already persisted
/// by the time this runs, and an SMTP failure (e.g. not configured yet) must
/// not turn a successful create/resend into a 500 — the caller can always
/// retry via resend-verification.
/// </summary>
public sealed class VerificationProbeSender(
	IEmailSender emailSender,
	ILogger<VerificationProbeSender> logger
)
{
	public async Task SendAsync(
		string mailboxAddress,
		string code,
		CancellationToken cancellationToken = default
	)
	{
		var message = new OutgoingEmailMessage(mailboxAddress, BuildSubject(code), BuildBody(code));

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

	private static string BuildBody(string code) =>
		$"""
			Questo messaggio verifica che il filtro di inoltro sia configurato correttamente.

			Non è necessario fare nulla: se il filtro funziona, questo messaggio verrà
			inoltrato automaticamente alla casella operativa di StoCash e la connessione
			risulterà verificata.

			Codice: {code}
			""";
}
