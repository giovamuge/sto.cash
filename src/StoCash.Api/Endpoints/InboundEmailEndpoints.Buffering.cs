using System.Security.Cryptography;
using StoCash.Api.Hosting;
using StoCash.Email.Inbound;

namespace StoCash.Api.Endpoints;

// Holding a relayed message whole, within bounds, before its signature is checked.
public static partial class InboundEmailEndpoints
{
	/// <summary>
	/// Where the buffer starts. Never the caller's Content-Length: that is a
	/// claim, and a 25 MB one would be reserved before a byte was checked.
	/// </summary>
	private const int InitialBufferBytes = 64 * 1024;

	/// <summary>
	/// Reads the body once, hashing as it goes, so the signature can be
	/// checked before anything parses it. Pooled read buffer; the message
	/// itself has to be held whole, since MIME is parsed only once it is known
	/// to be genuine.
	/// </summary>
	private static async Task<BufferedBody> BufferAsync(
		HttpRequest request,
		CancellationToken cancellationToken
	)
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var content = await BoundedBody.ReadAsync(
			request,
			MaxMessageBytes,
			InitialBufferBytes,
			hash,
			cancellationToken
		);

		return content is null
			? new BufferedBody(null, string.Empty)
			: new BufferedBody(content, RelaySignature.BodyDigest(hash.GetHashAndReset()));
	}

	private readonly record struct BufferedBody(MemoryStream? Content, string Digest) : IDisposable
	{
		public void Dispose() => Content?.Dispose();
	}
}
