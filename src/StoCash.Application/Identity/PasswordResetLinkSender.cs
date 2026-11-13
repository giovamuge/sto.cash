using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;

namespace StoCash.Application.Identity;

/// <summary>
/// Sends the link that lets an owner choose a new password. Best-effort like
/// <see cref="VerificationLinkSender"/>: the request is answered the same
/// whether or not the mail left, and the owner can ask again.
/// </summary>
public sealed class PasswordResetLinkSender(
	IEmailSender emailSender,
	IOptions<AuthOptions> options,
	ILogger<PasswordResetLinkSender> logger
)
{
	public async Task SendAsync(
		string emailAddress,
		string token,
		CancellationToken cancellationToken = default
	)
	{
		var link = $"{options.Value.PublicBaseUrl.TrimEnd('/')}/reset-password?token={token}";
		var message = new OutgoingEmailMessage(emailAddress, Subject, BuildBody(link));

		try
		{
			await emailSender.SendAsync(message, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// The address is logged, the token never is: a reset link in a
			// log file is the account.
			logger.LogWarning(
				ex,
				"Failed to send password reset link to {Recipient}",
				emailAddress
			);
		}
	}

	private const string Subject = "Reimposta la tua password";

	private static string BuildBody(string link) =>
		$"""
			Abbiamo ricevuto una richiesta di reimpostare la password del tuo account sto.cash.

			Apri questo link per sceglierne una nuova:

			{link}

			Il link è valido per un'ora e può essere usato una sola volta.
			Se non l'hai chiesto tu, ignora questo messaggio: la tua password resta quella di prima.
			""";
}
