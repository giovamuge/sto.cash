using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace StoCash.Application.Tests;

/// <summary>
/// Wallet settings with certificates made on the spot, in the shape real ones
/// arrive: a pass certificate with its key as base64 .p12, and the root that
/// issued it standing in for Apple's WWDR.
/// </summary>
internal static class TestWalletCertificates
{
	/// <summary>A root standing in for WWDR, and a pass certificate it issued.</summary>
	internal static WalletOptions Configured()
	{
		using var rootKey = RSA.Create(2048);
		var rootRequest = new CertificateRequest(
			"CN=Test WWDR",
			rootKey,
			HashAlgorithmName.SHA256,
			RSASignaturePadding.Pkcs1
		);
		rootRequest.CertificateExtensions.Add(
			new X509BasicConstraintsExtension(true, false, 0, true)
		);
		using var root = rootRequest.CreateSelfSigned(
			DateTimeOffset.UtcNow.AddDays(-1),
			DateTimeOffset.UtcNow.AddYears(1)
		);

		using var passKey = RSA.Create(2048);
		var passRequest = new CertificateRequest(
			"CN=Pass Type ID: pass.cash.sto.test",
			passKey,
			HashAlgorithmName.SHA256,
			RSASignaturePadding.Pkcs1
		);
		using var issued = passRequest.Create(
			root,
			DateTimeOffset.UtcNow.AddHours(-1),
			DateTimeOffset.UtcNow.AddMonths(6),
			[1, 2, 3, 4]
		);
		using var pass = issued.CopyWithPrivateKey(passKey);

		return new WalletOptions
		{
			PassTypeIdentifier = "pass.cash.sto.test",
			TeamIdentifier = "TEAMID1234",
			CertificateBase64 = Convert.ToBase64String(
				pass.Export(X509ContentType.Pkcs12, "secret")
			),
			CertificatePassword = "secret",
			AppleWwdrCertificateBase64 = Convert.ToBase64String(root.Export(X509ContentType.Cert)),
		};
	}
}
