using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StoCash.Api.Hosting;

namespace StoCash.Api.Tests;

/// <summary>
/// The contracts are serialized by generated code, and the clients read the
/// shape reflection used to produce. A contract added without being listed in
/// StoCashJsonContext would silently fall back to reflection; these fail first.
/// </summary>
public class ContractJsonTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

	// What the API was configured with before the context existed.
	private static readonly JsonSerializerOptions Reflection = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() },
	};

	public static TheoryData<Type> Contracts()
	{
		var data = new TheoryData<Type>();
		foreach (
			var type in typeof(PaymentResponse)
				.Assembly.GetExportedTypes()
				.Where(type => type.Namespace == "StoCash.Api.Contracts")
				.Where(type => !type.IsAbstract)
		)
		{
			data.Add(type);
		}

		return data;
	}

	[Theory]
	[MemberData(nameof(Contracts))]
	public void EveryContractType_IsInTheContext(Type contract) =>
		Assert.NotNull(StoCashJsonContext.Default.GetTypeInfo(contract));

	[Fact]
	public void Context_WritesExactlyWhatReflectionWrote()
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			42.50m,
			"eur",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromHours(24),
			"IT60 X054 2811 1010 0000 0123 456"
		);
		var response = PaymentResponse.FromDomain(payment);

		Assert.Equal(
			JsonSerializer.Serialize(response, Reflection),
			JsonSerializer.Serialize(response, StoCashJsonContext.Default.PaymentResponse)
		);
		Assert.Equal(
			JsonSerializer.Serialize(new[] { response }, Reflection),
			JsonSerializer.Serialize(
				new[] { response },
				StoCashJsonContext.Default.PaymentResponseArray
			)
		);
	}

	[Fact]
	public void HttpOptions_ResolveContractsFromTheContext_AndEnumsAsStrings()
	{
		var services = new ServiceCollection().AddStoCashJson();
		using var provider = services.BuildServiceProvider();
		var options = provider.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

		Assert.Same(StoCashJsonContext.Default, options.TypeInfoResolverChain[0]);
		Assert.NotNull(options.GetTypeInfo(typeof(PaymentResponse)));
		Assert.Equal(
			"\"NeedsReview\"",
			JsonSerializer.Serialize(PaymentStatus.NeedsReview, options)
		);
	}
}
