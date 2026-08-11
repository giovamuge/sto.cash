using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace StoCash.Email.Tests;

public class MailTlsCertificateValidationTests
{
	[Fact]
	public void IsAcceptable_WithNoPolicyErrors_ReturnsTrue()
	{
		var result = MailTlsCertificateValidation.IsAcceptable(
			SslPolicyErrors.None,
			chainStatus: null
		);

		Assert.True(result);
	}

	[Fact]
	public void IsAcceptable_WhenOnlyRevocationStatusIsUnknown_ReturnsTrue()
	{
		var chainStatus = new[]
		{
			new X509ChainStatus { Status = X509ChainStatusFlags.RevocationStatusUnknown },
		};

		var result = MailTlsCertificateValidation.IsAcceptable(
			SslPolicyErrors.RemoteCertificateChainErrors,
			chainStatus
		);

		Assert.True(result);
	}

	[Fact]
	public void IsAcceptable_WhenRevocationIsOfflineAndUnknownTogether_ReturnsTrue()
	{
		var chainStatus = new[]
		{
			new X509ChainStatus { Status = X509ChainStatusFlags.RevocationStatusUnknown },
			new X509ChainStatus { Status = X509ChainStatusFlags.OfflineRevocation },
		};

		var result = MailTlsCertificateValidation.IsAcceptable(
			SslPolicyErrors.RemoteCertificateChainErrors,
			chainStatus
		);

		Assert.True(result);
	}

	[Fact]
	public void IsAcceptable_WhenChainHasAnUnrelatedError_ReturnsFalse()
	{
		var chainStatus = new[]
		{
			new X509ChainStatus { Status = X509ChainStatusFlags.RevocationStatusUnknown },
			new X509ChainStatus { Status = X509ChainStatusFlags.NotTimeValid },
		};

		var result = MailTlsCertificateValidation.IsAcceptable(
			SslPolicyErrors.RemoteCertificateChainErrors,
			chainStatus
		);

		Assert.False(result);
	}

	[Fact]
	public void IsAcceptable_WhenErrorIsNotAChainError_ReturnsFalse()
	{
		var result = MailTlsCertificateValidation.IsAcceptable(
			SslPolicyErrors.RemoteCertificateNameMismatch,
			chainStatus: null
		);

		Assert.False(result);
	}

	[Fact]
	public void IsAcceptable_WithChainErrorsButNoChainStatus_ReturnsFalse()
	{
		var result = MailTlsCertificateValidation.IsAcceptable(
			SslPolicyErrors.RemoteCertificateChainErrors,
			chainStatus: null
		);

		Assert.False(result);
	}
}
