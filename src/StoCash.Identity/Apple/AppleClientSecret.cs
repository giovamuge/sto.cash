using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using StoCash.Application.Configuration;

namespace StoCash.Identity.Apple;

/// <summary>
/// Apple's client secret: a JWT StoCash signs itself with ES256 and the .p8
/// key, naming the team (iss), the Services ID (sub) and Apple (aud). Minted
/// per exchange, valid for minutes, so there is no long-lived secret to rotate.
/// </summary>
internal static class AppleClientSecret
{
	internal const string Audience = "https://appleid.apple.com";

	private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

	public static string Create(AppleSignInCredentials credentials, DateTimeOffset now)
	{
		var header = Json(writer =>
		{
			writer.WriteString("alg", "ES256");
			writer.WriteString("kid", credentials.KeyId);
		});
		var payload = Json(writer =>
		{
			writer.WriteString("iss", credentials.TeamId);
			writer.WriteNumber("iat", now.ToUnixTimeSeconds());
			writer.WriteNumber("exp", (now + Lifetime).ToUnixTimeSeconds());
			writer.WriteString("aud", Audience);
			writer.WriteString("sub", credentials.ClientId);
		});

		var signingInput =
			$"{Base64Url.EncodeToString(header)}.{Base64Url.EncodeToString(payload)}";

		using var key = ImportKey(credentials.PrivateKey);
		// JWS wants the raw r‖s pair, which is .NET's default (IEEE P1363) format.
		var signature = key.SignData(
			Encoding.ASCII.GetBytes(signingInput),
			HashAlgorithmName.SHA256
		);

		return $"{signingInput}.{Base64Url.EncodeToString(signature)}";
	}

	/// <summary>The PEM as Apple gives it, or only its base64 body, as fits an environment variable.</summary>
	internal static ECDsa ImportKey(string privateKey)
	{
		var key = ECDsa.Create();
		var text = privateKey.Replace("\\n", "\n", StringComparison.Ordinal).Trim();
		if (text.Contains("-----BEGIN", StringComparison.Ordinal))
		{
			key.ImportFromPem(text);
		}
		else
		{
			key.ImportPkcs8PrivateKey(Convert.FromBase64String(text), out _);
		}

		return key;
	}

	private static byte[] Json(Action<Utf8JsonWriter> write)
	{
		using var buffer = new MemoryStream();
		using (var writer = new Utf8JsonWriter(buffer))
		{
			writer.WriteStartObject();
			write(writer);
			writer.WriteEndObject();
		}

		return buffer.ToArray();
	}
}
