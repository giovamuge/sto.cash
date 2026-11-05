using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using BenchmarkDotNet.Attributes;

namespace StoCash.Benchmarks;

/// <summary>
/// How an inbox entry is recognised again: a SHA-256 over the sender, subject,
/// time and body. The key method is private, so both versions are mirrored
/// here — the string-and-array one and the incremental one — and have to be
/// kept in step with <c>MailboxInbox.MessageKeyOf</c> by hand. The setup fails
/// if they ever disagree.
/// </summary>
[MemoryDiagnoser]
public class InboxKeyBenchmarks
{
	private const string From = "noreply@bank.test";
	private const string Subject = "Bonifico in entrata";
	private static readonly DateTimeOffset At = SampleNotifications.ReceivedAt;

	private string _body = string.Empty;

	[Params(5_000, 1_000_000)]
	public int BodyChars { get; set; }

	[GlobalSetup]
	public void Setup()
	{
		_body = string.Concat(Enumerable.Repeat("Importo: 42,50 EUR è ok. ", BodyChars / 25 + 1))[
			..BodyChars
		];
		if (Concatenated() != Incremental())
		{
			throw new InvalidOperationException("The two key computations disagree.");
		}
	}

	[Benchmark(Baseline = true, Description = "interpolated string, GetBytes, HashData")]
	public string Concatenated() =>
		Convert.ToHexString(
			SHA256.HashData(Encoding.UTF8.GetBytes($"{From}\n{Subject}\n{At.UtcTicks}\n{_body}"))
		);

	[Benchmark(Description = "IncrementalHash over encoded chunks")]
	public string Incremental()
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var encoder = Encoding.UTF8.GetEncoder();
		var bytes = ArrayPool<byte>.Shared.Rent(3 * 4096);

		try
		{
			Append(hash, encoder, bytes, $"{From}\n{Subject}\n{At.UtcTicks}\n", flush: false);
			Append(hash, encoder, bytes, _body, flush: true);
			return Convert.ToHexString(hash.GetHashAndReset());
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(bytes);
		}
	}

	private static void Append(
		IncrementalHash hash,
		Encoder encoder,
		byte[] bytes,
		string text,
		bool flush
	)
	{
		for (var start = 0; start < text.Length; start += 4096)
		{
			var chunk = text.AsSpan(start, Math.Min(4096, text.Length - start));
			var last = flush && start + chunk.Length == text.Length;
			var written = encoder.GetBytes(chunk, bytes, flush: last);
			hash.AppendData(bytes.AsSpan(0, written));
		}
	}
}
