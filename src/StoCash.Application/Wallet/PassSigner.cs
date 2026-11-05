using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;

namespace StoCash.Application.Wallet;

/// <summary>
/// Signs a pass's manifest the way Wallet verifies it: a detached PKCS #7
/// signature by the Pass Type ID certificate, carrying Apple's WWDR
/// intermediate and the signing time. The certificates are read from the
/// configuration once, on first use; with none configured there is no signer
/// and passes are not offered.
/// </summary>
public sealed class PassSigner(IOptions<WalletOptions> options, TimeProvider timeProvider)
{
	private readonly Lazy<(X509Certificate2 Pass, X509Certificate2 Intermediate)?> _certificates =
		new(() => Load(options.Value));

	public bool IsAvailable => options.Value.IsConfigured && _certificates.Value is not null;

	public byte[] Sign(byte[] manifest)
	{
		var (pass, intermediate) =
			_certificates.Value
			?? throw new InvalidOperationException("No Wallet certificate is configured.");

		var content = new SignedCms(new ContentInfo(manifest), detached: true);
		var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, pass)
		{
			IncludeOption = X509IncludeOption.EndCertOnly,
		};
		signer.Certificates.Add(intermediate);
		signer.SignedAttributes.Add(new Pkcs9SigningTime(timeProvider.GetUtcNow().UtcDateTime));
		content.ComputeSignature(signer);
		return content.Encode();
	}

	private static (X509Certificate2, X509Certificate2)? Load(WalletOptions options)
	{
		if (!options.IsConfigured)
		{
			return null;
		}

		var pass = X509CertificateLoader.LoadPkcs12(
			Convert.FromBase64String(options.CertificateBase64),
			options.CertificatePassword,
			X509KeyStorageFlags.DefaultKeySet
		);
		var intermediate = X509CertificateLoader.LoadCertificate(
			Convert.FromBase64String(options.AppleWwdrCertificateBase64)
		);
		return (pass, intermediate);
	}
}
