using System.Text.Json;
using System.Text.Json.Serialization;
using StoCash.Api.Contracts;

namespace StoCash.Benchmarks;

/// <summary>
/// What the API would register to serialize without reflection: the web
/// defaults it runs with today, enums as strings (the context's own switch, not
/// the reflection-based converter), and the list a payments endpoint returns.
/// Defined here only — the API does not use a context yet; this is the cost of
/// the difference, measured before anyone decides to take it.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<PaymentResponse>))]
internal sealed partial class BenchmarkJsonContext : JsonSerializerContext;
