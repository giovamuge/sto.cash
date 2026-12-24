using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using StoCash.Banking.Configuration;

namespace StoCash.Banking.EnableBanking;

/// <summary>
/// The bearer Enable Banking asks for: a JWT signed RS256 with the
/// application's key, its id as <c>kid</c>. One token serves an hour and is
/// reused until a minute before it ends. Written with the platform's RSA
/// rather than a JWT package: the token is three fixed claims.
/// </summary>
internal sealed class RequestSigner(
	IOptions<EnableBankingOptions> options,
	TimeProvider timeProvider
) : IDisposable
{
	private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
	private static readonly TimeSpan Margin = TimeSpan.FromMinutes(1);

	private readonly Lock _gate = new();
	private RSA? _key;
	private (string Token, DateTimeOffset ExpiresAt)? _cached;

	public string Token()
	{
		var now = timeProvider.GetUtcNow();
		lock (_gate)
		{
			if (_cached is { } cached && cached.ExpiresAt - now > Margin)
			{
				return cached.Token;
			}

			var expiresAt = now + Lifetime;
			var token = Sign(now, expiresAt);
			_cached = (token, expiresAt);
			return token;
		}
	}

	private string Sign(DateTimeOffset now, DateTimeOffset expiresAt)
	{
		var settings = options.Value;
		var header = $$"""{"typ":"JWT","alg":"RS256","kid":{{Quote(settings.ApplicationId)}}}""";
		var claims =
			$$"""{"iss":"enablebanking.com","aud":"api.enablebanking.com","iat":{{now.ToUnixTimeSeconds()}},"exp":{{expiresAt.ToUnixTimeSeconds()}}}""";
		var unsigned =
			$"{Base64Url(Encoding.UTF8.GetBytes(header))}.{Base64Url(Encoding.UTF8.GetBytes(claims))}";
		var signature = Key()
			.SignData(
				Encoding.ASCII.GetBytes(unsigned),
				HashAlgorithmName.SHA256,
				RSASignaturePadding.Pkcs1
			);
		return $"{unsigned}.{Base64Url(signature)}";
	}

	private RSA Key()
	{
		if (_key is not null)
		{
			return _key;
		}

		var settings = options.Value;
		// An env file holds one line per variable, so the PEM may arrive with
		// its line breaks written as \n.
		var pem =
			settings.PrivateKey.Length > 0
				? settings.PrivateKey.Replace("\\n", "\n", StringComparison.Ordinal)
				: File.ReadAllText(settings.PrivateKeyPath);
		var key = RSA.Create();
		key.ImportFromPem(pem);
		_key = key;
		return key;
	}

	private static string Quote(string value) =>
		System.Text.Json.JsonSerializer.Serialize(value, EnableBankingJsonContext.Default.String);

	private static string Base64Url(byte[] bytes) =>
		Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

	public void Dispose() => _key?.Dispose();
}
