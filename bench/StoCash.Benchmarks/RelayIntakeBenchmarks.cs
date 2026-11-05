using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using BenchmarkDotNet.Attributes;
using MimeKit;
using StoCash.Email.Inbound;

namespace StoCash.Benchmarks;

/// <summary>
/// What <c>POST /inbound/email</c> does with a message before it reads a
/// word of it: buffer the body while hashing it, verify the signature over
/// that digest, parse the MIME. The sizes are a bank notification, a message
/// with a scanned receipt, and the relay's own 25 MB ceiling.
///
/// The ceiling is the number to read. Headers are checked first, but they are
/// only a presence and a timestamp window, so a caller without the secret still
/// gets the whole body buffered and hashed before the signature fails; MIME
/// loading is reached only by a signed message. They are reported apart for
/// that reason.
///
/// The endpoint's buffering loop is private, so this mirrors it — same pooled
/// 81920-byte read, same 64 KB starting capacity — and has to be kept in step
/// with <c>InboundEmailEndpoints.BufferAsync</c> by hand.
/// </summary>
[MemoryDiagnoser]
public class RelayIntakeBenchmarks
{
	private const string Secret = "bench-relay-secret";
	private const string Recipient = "abcdefgh@in.test.sto.cash";
	private const int InitialBufferBytes = 64 * 1024;

	private static readonly DateTimeOffset Now = SampleNotifications.ReceivedAt;

	private string _digest = string.Empty;
	private string _timestamp = string.Empty;
	private string _signature = string.Empty;

	[Params(100_000, 1_000_000, 25_000_000)]
	public int MessageBytes { get; set; }

	internal byte[] Raw { get; private set; } = [];

	[GlobalSetup]
	public void Setup()
	{
		Raw = SampleRelayMessage.Create(MessageBytes);
		_digest = RelaySignature.BodyDigest(SHA256.HashData(Raw));
		_timestamp = Now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
		_signature = RelaySignature.Sign(Secret, _timestamp, Recipient, _digest);
	}

	[Benchmark(Description = "buffer the body while hashing it")]
	public async Task<int> BufferAndHash()
	{
		var (content, digest) = await BufferAsync();
		using (content)
		{
			return digest.Length + (int)content.Length;
		}
	}

	[Benchmark(Description = "RelaySignature.Verify")]
	public RelaySignatureCheck Verify() => Check(_digest);

	[Benchmark(Description = "MimeMessage.LoadAsync")]
	public Task<MimeMessage> LoadMime() => MimeMessage.LoadAsync(new MemoryStream(Raw, false));

	[Benchmark(Description = "MimeMessage.LoadAsync, persistent")]
	public Task<MimeMessage> LoadMimePersistent() =>
		MimeMessage.LoadAsync(new MemoryStream(Raw, false), persistent: true);

	/// <returns>The parsed message, or null if the signature had not held.</returns>
	[Benchmark(Description = "all three, in the endpoint's order")]
	public async Task<MimeMessage?> Intake()
	{
		var (content, digest) = await BufferAsync();
		using (content)
		{
			return Check(digest) == RelaySignatureCheck.Valid
				? await MimeMessage.LoadAsync(content, persistent: true)
				: null;
		}
	}

	private RelaySignatureCheck Check(string digest) =>
		RelaySignature.Verify(Secret, _timestamp, Recipient, digest, _signature, Now);

	private async Task<(MemoryStream Content, string Digest)> BufferAsync()
	{
		using var body = new MemoryStream(Raw, false);
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var content = new MemoryStream(InitialBufferBytes);
		var buffer = ArrayPool<byte>.Shared.Rent(81920);

		try
		{
			int read;
			while ((read = await body.ReadAsync(buffer)) > 0)
			{
				hash.AppendData(buffer, 0, read);
				content.Write(buffer, 0, read);
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(buffer);
		}

		content.Position = 0;
		return (content, RelaySignature.BodyDigest(hash.GetHashAndReset()));
	}
}
