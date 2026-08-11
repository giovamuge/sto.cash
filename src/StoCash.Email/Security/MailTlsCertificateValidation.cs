using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;

namespace StoCash.Email.Security;

/// <summary>
/// Certificate validation for IMAP/SMTP connections that soft-fails only on
/// revocation status: if the only reason the chain does not validate is that
/// revocation could not be checked (no OCSP responder, unreachable CRL), the
/// certificate is still accepted — the same behavior browsers use. Any other
/// error (expired, wrong host, untrusted root, ...) still fails the
/// connection.
/// </summary>
public static class MailTlsCertificateValidation
{
	private const X509ChainStatusFlags RevocationOnly =
		X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.OfflineRevocation;

	public static RemoteCertificateValidationCallback Create(string host, ILogger logger) =>
		(_, _, chain, sslPolicyErrors) =>
		{
			if (!IsAcceptable(sslPolicyErrors, chain?.ChainStatus))
			{
				return false;
			}

			if (sslPolicyErrors != SslPolicyErrors.None)
			{
				logger.LogWarning(
					"Accepting TLS certificate for {Host}: revocation status could not be "
						+ "determined, but the certificate is otherwise valid",
					host
				);
			}

			return true;
		};

	/// <summary>
	/// Pure decision: accept when there are no errors, or when every chain
	/// status entry is a revocation-related one.
	/// </summary>
	public static bool IsAcceptable(SslPolicyErrors sslPolicyErrors, X509ChainStatus[]? chainStatus)
	{
		if (sslPolicyErrors == SslPolicyErrors.None)
		{
			return true;
		}

		if (sslPolicyErrors != SslPolicyErrors.RemoteCertificateChainErrors || chainStatus is null)
		{
			return false;
		}

		foreach (var status in chainStatus)
		{
			if ((status.Status & ~RevocationOnly) != X509ChainStatusFlags.NoError)
			{
				return false;
			}
		}

		return true;
	}
}
