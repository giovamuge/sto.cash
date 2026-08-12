using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;

namespace StoCash.Application.Identity;

/// <summary>
/// Sends the link that proves someone can read the mail at an address.
///
/// Delivery is best-effort, the same as the notification-source probe: the
/// account and its token are already persisted by the time this runs, so an
/// SMTP failure must not turn a successful sign-up into a 500. The user can
/// always ask for another link.
/// </summary>
public sealed class VerificationLinkSender(
	IEmailSender emailSender,
	IOptions<AuthOptions> options,
	ILogger<VerificationLinkSender> logger
)
{
	public async Task SendAsync(
		string emailAddress,
		string token,
		CancellationToken cancellationToken = default
	)
	{
		var link = $"{options.Value.PublicBaseUrl.TrimEnd('/')}/auth/verify-email?token={token}";
		var message = new OutgoingEmailMessage(emailAddress, Subject, BuildBody(link));

		try
		{
			await emailSender.SendAsync(message, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// The address is logged, the token never is: a verification link
			// in a log file is a working credential.
			logger.LogWarning(ex, "Failed to send verification link to {Recipient}", emailAddress);
		}
	}

	private const string Subject = "Conferma il tuo indirizzo email";

	private static string BuildBody(string link) =>
		$"""
			Conferma il tuo indirizzo email per completare la registrazione a sto.cash.

			Apri questo link:

			{link}

			Il link è valido per un tempo limitato e può essere usato una sola volta.
			Se non hai richiesto tu la registrazione, ignora questo messaggio.
			""";
}
