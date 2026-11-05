using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization;
using BenchmarkDotNet.Attributes;
using StoCash.Api.Contracts;

namespace StoCash.Benchmarks;

/// <summary>
/// Serializing a page of 100 payments the way the API does (reflection-based
/// System.Text.Json, web defaults, <c>JsonStringEnumConverter</c> — as
/// <c>Program.cs</c> configures it) against a source-generated context.
///
/// Both write into one reused buffer through one reused writer, so the
/// allocation column is the serializer's own and not the output array's, which
/// would be the same for both. The check requires the two to write the same
/// bytes: a faster serializer that says something else is not an alternative.
/// </summary>
[MemoryDiagnoser]
public class JsonBenchmarks
{
	private readonly JsonSerializerOptions _reflection = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() },
	};

	private readonly ArrayBufferWriter<byte> _buffer = new(64 * 1024);
	private Utf8JsonWriter _writer = null!;
	private List<PaymentResponse> _payments = [];

	internal ReadOnlyMemory<byte> Written => _buffer.WrittenMemory;

	[GlobalSetup]
	public void Setup()
	{
		_writer = new Utf8JsonWriter(_buffer);
		_payments = SamplePayments.Create(100);
	}

	[Benchmark(Baseline = true, Description = "reflection + JsonStringEnumConverter (as the API)")]
	public int Reflection()
	{
		Begin();
		JsonSerializer.Serialize(_writer, _payments, _reflection);
		return End();
	}

	[Benchmark(Description = "source-generated JsonSerializerContext")]
	public int SourceGenerated()
	{
		Begin();
		JsonSerializer.Serialize(
			_writer,
			_payments,
			BenchmarkJsonContext.Default.ListPaymentResponse
		);
		return End();
	}

	private void Begin()
	{
		_buffer.ResetWrittenCount();
		_writer.Reset(_buffer);
	}

	private int End()
	{
		_writer.Flush();
		return _buffer.WrittenCount;
	}
}
